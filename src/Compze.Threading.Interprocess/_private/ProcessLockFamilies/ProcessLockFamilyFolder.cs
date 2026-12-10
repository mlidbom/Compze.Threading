using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Compze.Threading.Interprocess._private.ProcessLocks;

namespace Compze.Threading.Interprocess._private.ProcessLockFamilies;

///<summary>The folder of an <see cref="IProcessLockFamily"/>, and the files the family keeps in it: its <see cref="Guard"/>, and for each lock name in<br/>
/// use a lock file, named after a hash of the name, beside the files its holder describes itself in.</summary>
///<remarks>The lock file's name is the first 16 bytes of the SHA-256 of the lock name's UTF-8, in lowercase hex, followed by <c>.lock</c>: no rule of<br/>
/// a file system's names reaches the lock names, and two names differ even where a file system ignores case. Processes built against different<br/>
/// versions of Compze.Threading.Interprocess share a family's folder, so the hash and the guard's name are a format kept across versions.</remarks>
sealed class ProcessLockFamilyFolder
{
   const string LockFileExtension = ".lock";
   const int LockFileHashBytes = 16;

   ///<summary>The folders whose first-use-sweep this process has begun, by their full paths, which a file system that ignores case compares so too.</summary>
   static readonly ConcurrentDictionary<string, bool> SweptByThisProcess = new(OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

   readonly DirectoryInfo _folder;

   internal ProcessLockFamilyFolder(DirectoryInfo folder)
   {
      _folder = folder;
      Guard = new ProcessLockFamilyGuard(folder);
   }

   internal ProcessLockFamilyGuard Guard { get; }

   internal string FullPath => _folder.FullName;

   internal ProcessLockFile LockFileOf(string lockName) => ProcessLockFile.Of(new FileInfo(Path.Combine(_folder.FullName, LockFileNameOf(lockName))));

   ///<summary>The first-use-sweep, the first time this process calls it for the folder: deletes the files of every lock of the family that is<br/>
   /// free, which a release that found another lock being taken left, or a holder that died. One lock file at a time, as its holder, holding the<br/>
   /// <see cref="Guard"/> exclusively meanwhile: a file whose lock is held, or whose guard someone is holding, or, on Windows, that something has<br/>
   /// open without sharing its deletion, it leaves as it is.</summary>
   internal void SweepOnceInThisProcess()
   {
      if(!SweptByThisProcess.TryAdd(Path.TrimEndingDirectorySeparator(_folder.FullName), true)) return;

      foreach(var lockFile in LockFilesInTheFolder()) DeleteIfFree(ProcessLockFile.Of(lockFile));
   }

   void DeleteIfFree(ProcessLockFile lockFile)
   {
      using var exclusiveGuard = Guard.TryHoldExclusively();
      if(exclusiveGuard == null) return;

      using var hold = lockFile.TryHoldWithoutADescription();
      if(hold != null) lockFile.DeleteReleasing(hold);
   }

   ///<summary>The lock files in the folder now, which no deletion touches while they are listed.</summary>
   IReadOnlyList<FileInfo> LockFilesInTheFolder() => _folder.GetFiles("*" + LockFileExtension).Where(IsALockFileOfAFamily).ToList();

   static bool IsALockFileOfAFamily(FileInfo file) =>
      file.Name.Length == LockFileHashBytes * 2 + LockFileExtension.Length
   && file.Name.EndsWith(LockFileExtension, StringComparison.Ordinal)
   && file.Name[..(LockFileHashBytes * 2)].All(char.IsAsciiHexDigitLower);

   static string LockFileNameOf(string lockName) =>
      Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(lockName)).AsSpan(0, LockFileHashBytes)) + LockFileExtension;
}
