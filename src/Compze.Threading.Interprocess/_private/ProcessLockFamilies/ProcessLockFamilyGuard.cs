using Compze.Threading._internal;
using Compze.Threading.Interprocess._private.ProcessLocks;

namespace Compze.Threading.Interprocess._private.ProcessLockFamilies;

///<summary>The guard of an <see cref="IProcessLockFamily"/>: the file <c>family.guard</c> in its folder, which the family never deletes. Whatever<br/>
/// opens a lock's files holds the guard shared meanwhile, and a deletion of a lock's files holds it exclusively, as the holder of that lock. So no<br/>
/// new waiter can join during deletion. Windows refuses to delete a file open for tickets. Linux checks for outstanding tickets<br/>
/// under this guard before unlinking the file, so a queue cannot split across two files.</summary>
///<remarks>Held shared, the guard is opened for reading, sharing reading: shared holds never keep each other out. Held exclusively, it is opened<br/>
/// sharing nothing, which fails while anyone has it open, and keeps everyone out meanwhile. On Windows that is the file's sharing; on Unix, .NET<br/>
/// takes a <c>flock</c> as it opens a file, exclusive when it shares nothing, and shared otherwise.</remarks>
sealed class ProcessLockFamilyGuard
{
   const string FileName = "family.guard";

   ///<summary>How long a shared hold waits for a deletion before it throws. A deletion holds the guard for a fraction of a millisecond, so only a<br/>
   /// process stopped mid-deletion, such as one paused in a debugger, or another program that has the guard open sharing nothing, takes this long.</summary>
   static readonly WaitTimeout LongestWaitForADeletion = WaitTimeout.Seconds(30);

   ///<summary>How long a shared hold pauses between its tries while a deletion holds the guard.</summary>
   static readonly TimeSpan PauseBetweenTries = TimeSpan.FromMilliseconds(1);

   readonly string _path;

   internal ProcessLockFamilyGuard(DirectoryInfo folder) => _path = Path.Combine(folder.FullName, FileName);

   ///<summary>Holds the guard shared until the returned hold is disposed: at once, unless a deletion holds it exclusively, which this waits for.</summary>
   internal IDisposable HoldShared(CancellationToken cancellationToken)
   {
      var wait = StartedWait.Begin(LongestWaitForADeletion);
      while(true)
      {
         var sharedHold = TryOpen(FileShare.Read);
         if(sharedHold != null) return sharedHold;
         if(wait.HasExpired) throw new TimeoutException($"Gave up after {LongestWaitForADeletion} waiting to hold the guard {_path} of a process lock family, which deleting a lock's files holds for a fraction of a millisecond: a process stopped while it deleted them, such as one paused in a debugger, or another program has the guard open, sharing nothing.");

         cancellationToken.WaitHandle.WaitOne(PauseBetweenTries);
         cancellationToken.ThrowIfCancellationRequested();
      }
   }

   ///<summary>Holds the guard exclusively until the returned hold is disposed: or returns null at once, if anyone has it open.</summary>
   internal IDisposable? TryHoldExclusively() => TryOpen(FileShare.None);

   FileStream? TryOpen(FileShare share)
   {
      try
      {
         return new FileStream(_path, FileMode.OpenOrCreate, FileAccess.Read, share);
      }
      catch(IOException exception) when(FileOpeningRefusal.IsBySharing(exception))
      {
         return null;
      }
   }
}
