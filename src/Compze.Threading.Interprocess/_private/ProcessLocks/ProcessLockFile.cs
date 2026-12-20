namespace Compze.Threading.Interprocess._private.ProcessLocks;

///<summary>The file an <see cref="IProcessLock"/> is. Its holder keeps it open in a way that keeps every other holder out, and the operating system<br/>
/// closes it when the holder's process dies. The holder describes itself in the adjacent <c>{file}.holder</c>.</summary>
abstract class ProcessLockFile
{
   internal static ProcessLockFile Of(FileInfo file) =>
      OperatingSystem.IsWindows() ? new WindowsProcessLockFile(file) : new UnixProcessLockFile(file);

   protected ProcessLockFile(FileInfo file)
   {
      LockFilePath = file.FullName;
      HolderDescriptionFilePath = $"{file.FullName}.holder";
   }

   internal string LockFilePath { get; }
   protected string HolderDescriptionFilePath { get; }

   ///<summary>Only the first waiter tries to become the holder. A family holds its guard shared while we join the queue<br/>
   /// and while we open the file as a holder, so both operations always see the same file.</summary>
   internal IProcessLockHold? TryHold(string purpose, ProcessLockWait wait) =>
      wait.IsFirstInLine(LockFilePath) ? TryHoldDescribingItsHolderBy(HoldersDescription.OfThisProcessHoldingItFor(purpose)) : null;

   ///<summary>As <see cref="TryHold"/>, but writes no description: for a holder that takes the lock only to delete its files, as an<br/>
   /// <see cref="IProcessLockFamily"/>'s first-use-sweep does, and leaves no description behind.</summary>
   internal IProcessLockHold? TryHoldWithoutADescription() => TryHoldDescribingItsHolderBy(null);

   ///<summary>Deletes the holder's description, then releases <paramref name="hold"/>, which holds this file, then deletes the file, as<br/>
   /// <see cref="DeleteTheFreeLockFile"/> can: a held lock's files deleted, the lock released either way. The description goes first, so a deletion<br/>
   /// cut short leaves a lock file, which is free once released, never a description beside no lock file.</summary>
   ///<remarks>Only for <see cref="IProcessLockFamily"/>, while its guard is held exclusively: no other holder may open the file meanwhile, or, on Unix,<br/>
   /// one who did would hold a lock on a deleted file while another creates the file anew.</remarks>
   internal void DeleteReleasing(IProcessLockHold hold)
   {
      try
      {
         DeleteTheHoldersDescription();
      }
      finally
      {
         hold.Dispose();
      }
      DeleteTheFreeLockFile();
   }

   ///<summary>What the last holder wrote of what it holds the lock for: null if no holder has written it yet.</summary>
   internal abstract string? FindLastHolderDescription();

   ///<summary>Opens the file in the way that keeps every other holder out: or returns null if another holder has it open so.</summary>
   protected abstract FileStream? TryOpenAsItsHolder();

   ///<summary>Asserts, once this holder has opened the file, that the opening keeps every other holder out, where an operating system may not.</summary>
   protected virtual void AssertThatTheFileKeepsASecondHolderOut() {}

   ///<summary>Publishes the description after taking the lock, so waiters can read it independently of the holder.</summary>
   protected abstract void WriteTheHolderDescription(FileStream lockFile, string holderDescription);

   ///<summary>Deletes every file in which a holder describes itself, as the holder deleting the lock file.</summary>
   protected abstract void DeleteTheHoldersDescription();

   ///<summary>Deletes the lock file, which no holder holds, as <see cref="DeleteReleasing"/> does once it has released the lock: or leaves it, free, if<br/>
   /// the operating system refuses to delete it at that moment, for a later release of the lock, or an <see cref="IProcessLockFamily"/>'s<br/>
   /// first-use-sweep, to delete.</summary>
   protected abstract void DeleteTheFreeLockFile();

   IProcessLockHold? TryHoldDescribingItsHolderBy(string? holderDescription)
   {
      var lockFile = TryOpenAsItsHolder();
      try
      {
         if(lockFile == null) return null;

         AssertThatTheFileKeepsASecondHolderOut();
         if(holderDescription != null) WriteTheHolderDescription(lockFile, holderDescription);
         var hold = new ProcessLockFileHold(lockFile);
         lockFile = null; //The hold has it now: what follows must not close it.
         return hold;
      }
      finally
      {
         //Unless the hold has it: a lock file whose holder description couldn't be written must not leave the lock held with no hold to release it.
         lockFile?.Dispose();
      }
   }
}
