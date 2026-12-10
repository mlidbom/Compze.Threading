using Compze.Threading.Interprocess._private.ProcessLocks;

namespace Compze.Threading.Interprocess._private.ProcessLockFamilies;

///<summary>A held lock of an <see cref="IProcessLockFamily"/>. Disposing it releases the lock, from whichever thread disposes it, and only the first<br/>
/// time, and deletes the lock's files as it does, unless someone holds the family's guard at that instant, as a take of another lock does, or,<br/>
/// on Windows, something has the lock's file open without sharing its deletion: release-deletion. What it leaves, a later release of the same lock<br/>
/// name, or a first-use-sweep, deletes.</summary>
sealed class ProcessLockOfAFamilyHold : IProcessLockHold
{
   readonly ProcessLockFile _lockFile;
   readonly ProcessLockFamilyGuard _guard;
   IProcessLockHold? _lockFileHold;

   internal ProcessLockOfAFamilyHold(ProcessLockFile lockFile, IProcessLockHold lockFileHold, ProcessLockFamilyGuard guard)
   {
      _lockFile = lockFile;
      _lockFileHold = lockFileHold;
      _guard = guard;
   }

   public void Dispose()
   {
      if(Interlocked.Exchange(ref _lockFileHold, null) is not {} lockFileHold) return;

      try
      {
         using var exclusiveGuard = _guard.TryHoldExclusively();
         if(exclusiveGuard != null) _lockFile.DeleteReleasing(lockFileHold);
      }
      finally
      {
         lockFileHold.Dispose(); //Released whatever the deletion did: a hold disposed again does nothing.
      }
   }
}
