using System.Runtime.Versioning;

namespace Compze.Threading.Interprocess._private.ProcessLocks;

///<summary>A Windows holder locks one byte beyond the lock file's contents. Its handle only needs read access, so ordinary readers<br/>
/// can keep the file open throughout a hand-over. Sharing for reading also excludes earlier Compze holders, which open the same file for writing.</summary>
[SupportedOSPlatform("windows")]
sealed class WindowsProcessLockFile : ProcessLockFile
{
   const long OwnershipByte = long.MaxValue - 1;

   readonly WindowsProcessLockHolderDescriptionFile _holderDescriptionFile;

   internal WindowsProcessLockFile(FileInfo file) : base(file) =>
      _holderDescriptionFile = new WindowsProcessLockHolderDescriptionFile(HolderDescriptionFilePath);

   protected override FileStream? TryOpenAsItsHolder()
   {
      FileStream? file = null;
      try
      {
         file = File.Open(LockFilePath, FileMode.OpenOrCreate, FileAccess.Read, FileShare.Read);
         file.Lock(OwnershipByte, 1);
         var heldFile = file;
         file = null;
         return heldFile;
      }
      catch(IOException exception) when(exception.HResult is FileOpeningRefusal.WindowsLockViolation or FileOpeningRefusal.WindowsSharingViolation)
      {
         return null;
      }
      finally
      {
         file?.Dispose();
      }
   }

   protected override void WriteTheHolderDescription(FileStream lockFile, string holderDescription) =>
      _holderDescriptionFile.Write(lockFile, holderDescription);

   protected override void DeleteTheHoldersDescription() => _holderDescriptionFile.Delete();

   ///<summary>Deletes the lock file, unless someone has it open without sharing its deletion, as an ordinary reader may throughout a hand-over:<br/>
   /// Windows deletes no file open so, and no one can delete it in a way such a reader can't block. The free lock file then stays.</summary>
   protected override void DeleteTheFreeLockFile()
   {
      try
      {
         File.Delete(LockFilePath);
      }
      catch(IOException exception) when(exception.HResult == FileOpeningRefusal.WindowsSharingViolation)
      {
         //Left as it is: free, it keeps no one out, and a later release of the lock, or a first-use-sweep, deletes it.
      }
   }

   internal override string? FindLastHolderDescription()
   {
      if(!File.Exists(LockFilePath)) return null;

      using var file = OpenUnlessAnEarlierHolderIsWriting();
      if(file != null) return _holderDescriptionFile.LastDescription(file);

      using var earlierHoldersFile = File.Open(LockFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
      return WindowsProcessLockHolderDescriptionFile.ReadEarlierVersionsDescription(earlierHoldersFile);
   }

   FileStream? OpenUnlessAnEarlierHolderIsWriting()
   {
      try
      {
         return File.Open(LockFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
      }
      catch(IOException exception) when(exception.HResult == FileOpeningRefusal.WindowsSharingViolation)
      {
         return null;
      }
   }
}
