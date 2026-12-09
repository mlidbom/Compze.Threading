using System.Buffers.Binary;

namespace Compze.Threading.Interprocess.ResourceAccess._private;

///<summary>The file an <see cref="IInterprocessObject{T}"/> keeps its committed value in. Each instance maps it into memory once and keeps it<br/>
/// mapped, so a read or an update opens no file. Its mutex serializes every access, including first creation and deletion.</summary>
///<remarks>The file holds a header, then two slots of the same capacity. One slot holds the committed value. An update writes the next value<br/>
/// into the other slot, then commits it by switching the header's <see cref="Commit"/> in one 8-byte store. A writer killed before that store<br/>
/// leaves the committed value as it was.</remarks>
///<remarks>Each instance reads the header at every access, so it notices what another process changed in the file's layout: an instance that<br/>
/// needed bigger slots grew them, or the file was deleted, or replaced in a form this version can't map. It then maps the object's file again.</remarks>
sealed partial class InterprocessObjectFile : IDisposable
{
   ///<summary>The version of the format this version keeps the file in: see <see cref="IInterprocessObject.FileFormatVersion"/>. Format version 2,<br/>
   /// of Compze.Threading.Interprocess 0.17 and 0.18, kept a single value, replaced by renaming a new file over the old one.</summary>
   internal const int FormatVersion = 3;

   ///<summary>The first four bytes of every file this version writes, which say what format the rest is in: <see cref="FormatVersion"/>, negated.<br/>
   /// Versions before the format existed wrote the length of the content there, and lock the file by another mutex, so the two must never share<br/>
   /// a file. The format is negative, which such a version refuses as the length of the content, and this version refuses a file that begins<br/>
   /// with anything else.</summary>
   const int Format = -FormatVersion;

   ///<summary>The format word of a file that holds no object: one being created, whose creator writes <see cref="Format"/> over it last, and one<br/>
   /// deleted, over whose <see cref="Format"/> <see cref="Delete"/> writes it through a handle it opened before deleting the file. Every instance that<br/>
   /// still has a deleted file mapped then maps the object's file again at its next access.</summary>
   const int FormatOfAFileHoldingNoObject = 0;

   const int SlotCapacityOffset = sizeof(int);
   const int CommitOffset = 2 * sizeof(int);
   const int HeaderSize = CommitOffset + sizeof(long);

   readonly int _maxBytes;
   readonly string _stagingPath;
   Mapping? _mapping;
   internal string FilePath { get; }
   internal bool Exists => File.Exists(FilePath);

   ///<summary>True if the object's file exists and is complete: neither empty, nor with the format word of a file being created. A process killed<br/>
   /// while it created the file leaves it incomplete, which reads as missing, so that the next new instance creates it again.</summary>
   internal bool IsComplete
   {
      get
      {
         if(!Exists) return false;
         using var file = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 1);
         return !IsIncomplete(file);
      }
   }

   internal InterprocessObjectFile(FileInfo file, int maxBytes)
   {
      FilePath = file.FullName;
      _stagingPath = FilePath + ".pending";
      _maxBytes = maxBytes;
   }

   ///<summary>Creates the file holding the default value, unless a complete one is in place: see <see cref="CreateInPlace"/>.</summary>
   internal void CreateIfMissing(Func<byte[]> serializeDefault)
   {
      if(!IsComplete) CreateInPlace(ContentThatFits(serializeDefault()));
   }

   internal byte[] Read() => TheMappingOfTheObjectsFile().CommittedContent();

   ///<summary>Commits <paramref name="content"/> in the slot that doesn't hold the committed value. A process that dies during the write leaves the<br/>
   /// previous commit readable.</summary>
   internal void Write(byte[] content) => TheMappingOfTheObjectsFile().WriteAndCommit(ContentThatFits(content));

   ///<summary>Writes <paramref name="content"/> as <see cref="Write"/> does, after keeping a copy of the file's current bytes in a new file beside it,<br/>
   /// whose path it returns. A value too large for the object keeps nothing.</summary>
   ///<remarks>Called once a read failed. When the file is in this version's format, only its content couldn't be read, and the value is committed as<br/>
   /// an update commits one. Otherwise the file is replaced by one in this version's format, staged before the copy is made and renamed into place<br/>
   /// after it, so that the file is complete at every moment.</remarks>
   internal string WriteKeepingTheCommittedBytes(byte[] content)
   {
      ContentThatFits(content);
      if(_mapping is {} mapping)
      {
         var keptIn = KeepACopyOfTheFile();
         mapping.WriteAndCommit(content);
         return keptIn;
      }

      Stage(content);
      var keptTheUnmappableFileIn = KeepACopyOfTheFile();
      File.Move(_stagingPath, FilePath, overwrite: true);
      return keptTheUnmappableFileIn;
   }

   ///<summary>Deletes the file, then marks the deleted file as deleted, so that every instance that has it mapped maps the object's file again at its<br/>
   /// next access, rather than going on sharing the deleted file with the others that have it mapped.</summary>
   internal void Delete()
   {
      File.Delete(_stagingPath);
      if(!Exists) return;
      using var deleted = new FileStream(FilePath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete, bufferSize: 1);
      File.Delete(FilePath);
      Span<byte> format = stackalloc byte[sizeof(int)];
      BinaryPrimitives.WriteInt32LittleEndian(format, FormatOfAFileHoldingNoObject);
      deleted.Write(format);
   }

   public void Dispose() => Unmap();

   ///<summary>This instance's mapping of the object's file: the one it has, unless another process has changed the file's layout since, or replaced<br/>
   /// or deleted the file, and then a mapping of the file now in place.</summary>
   Mapping TheMappingOfTheObjectsFile()
   {
      if(_mapping is { StillMapsTheObjectsFile: false }) Unmap();
      return _mapping ??= Mapping.Of(this);
   }

   void Unmap()
   {
      _mapping?.Dispose();
      _mapping = null;
   }

   byte[] ContentThatFits(byte[] content)
   {
      if(content.Length > _maxBytes)
         throw new InvalidOperationException($"Data size {content.Length} exceeds maximum capacity {_maxBytes} bytes");
      return content;
   }

   ///<summary>Writes the object's file at its path, holding <paramref name="content"/> as its committed value, over an incomplete file if one is there:<br/>
   /// the header with the format word of a file holding no object, the content and the file's full length, and the format word last. Each write<br/>
   /// reaches the file before the next begins, so a process killed at any point leaves a file that is complete, or incomplete and read as missing.</summary>
   void CreateInPlace(byte[] content)
   {
      using var file = new FileStream(FilePath, FileMode.Create, FileAccess.Write, FileShare.Read | FileShare.Delete, bufferSize: 1);
      Span<byte> header = stackalloc byte[HeaderSize];
      BinaryPrimitives.WriteInt32LittleEndian(header, FormatOfAFileHoldingNoObject);
      BinaryPrimitives.WriteInt32LittleEndian(header[SlotCapacityOffset..], _maxBytes);
      BinaryPrimitives.WriteInt64LittleEndian(header[CommitOffset..], new Commit(slot: 0, content.Length).Word);
      file.Write(header);
      file.Write(content);
      file.SetLength(SizeOfAFileWhoseSlotsHold(_maxBytes));
      file.Position = 0;
      BinaryPrimitives.WriteInt32LittleEndian(header, Format);
      file.Write(header[..sizeof(int)]);
   }

   ///<summary>Writes a file in this version's format beside the object's file, holding <paramref name="content"/> as its committed value.</summary>
   void Stage(byte[] content)
   {
      File.Delete(_stagingPath); // A killed writer can leave its staging file owned by a different account.
      using var staging = File.Open(_stagingPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read | FileShare.Delete);
      Span<byte> header = stackalloc byte[HeaderSize];
      BinaryPrimitives.WriteInt32LittleEndian(header, Format);
      BinaryPrimitives.WriteInt32LittleEndian(header[SlotCapacityOffset..], _maxBytes);
      BinaryPrimitives.WriteInt64LittleEndian(header[CommitOffset..], new Commit(slot: 0, content.Length).Word);
      staging.Write(header);
      staging.Write(content);
      staging.SetLength(SizeOfAFileWhoseSlotsHold(_maxBytes));
   }

   string KeepACopyOfTheFile()
   {
      var keptIn = $"{FilePath}.unreadable-{DateTime.UtcNow:yyyyMMdd'T'HHmmss'Z'}-{Guid.NewGuid():N}";
      using var original = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
      using var copy = new FileStream(keptIn, FileMode.CreateNew, FileAccess.Write, FileShare.None);
      original.CopyTo(copy);
      return keptIn;
   }

   static long SizeOfAFileWhoseSlotsHold(int slotCapacity) => HeaderSize + 2L * slotCapacity;

   ///<summary>True if <paramref name="file"/> is a file a creator didn't finish: empty, or a header long or longer with the format word of a file<br/>
   /// holding no object. A creator writes the whole header at once, so a file shorter than a header, but not empty, is no file of an unfinished<br/>
   /// creation: it is unreadable, as a file an earlier version wrote, with content shorter than a header, is.</summary>
   static bool IsIncomplete(FileStream file)
   {
      if(file.Length == 0) return true;
      if(file.Length < HeaderSize) return false;
      Span<byte> format = stackalloc byte[sizeof(int)];
      RandomAccess.Read(file.SafeFileHandle, format, fileOffset: 0);
      return BinaryPrimitives.ReadInt32LittleEndian(format) == FormatOfAFileHoldingNoObject;
   }

   FileNotFoundException IncompleteFile() =>
      new($"The interprocess object's file {FilePath} is incomplete: a process was killed while it created it. The next new instance of the object creates it again.", FilePath);

   InterprocessObjectDeserializationException InvalidContent(string reason) => new(FilePath, new InvalidDataException(reason));

   static string WhyThisVersionCannotReadTheFormat(int format) =>
      format switch
      {
         >= 0 => "The file doesn't begin with its format: an earlier version of Compze.Threading.Interprocess wrote it, or it is no interprocess object's file. "
               + "A process of an earlier version locks the file by another mutex, so the two can't share it: give this version's object a file of its own.",
         > Format => $"The file is in format version {-format}, which an earlier version of Compze.Threading.Interprocess wrote, and this version, of format "
                   + $"version {FormatVersion}, can't read: give this version's object a file of its own, such as one named by IInterprocessObject.FileFormatVersion.",
         _ => $"The file is in format version {-format}, which a later version of Compze.Threading.Interprocess wrote, and this version, of format "
            + $"version {FormatVersion}, can't read: give this version's object a file of its own, such as one named by IInterprocessObject.FileFormatVersion."
      };
}
