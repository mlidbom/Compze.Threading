using Compze.Threading.Interprocess._private.ProcessLocks;

namespace Compze.Threading.Interprocess._private.ProcessLockFamilies;

///<summary>The <see cref="IProcessLock"/> of one lock name of an <see cref="IProcessLockFamily"/>. A try to take it holds the family's guard shared<br/>
/// while it opens the lock's file, and closes the file again before it lets go of the guard if another holder holds the lock: outside the guard,<br/>
/// only the holder and waiters with tickets keep it open.</summary>
sealed class ProcessLockOfAFamily : ProcessLockTakenByTries
{
   readonly ProcessLockFamilyFolder _family;
   readonly string _lockName;
   readonly ProcessLockFile _lockFile;

   internal ProcessLockOfAFamily(ProcessLockFamilyFolder family, string lockName)
   {
      _family = family;
      _lockName = lockName;
      _lockFile = family.LockFileOf(lockName);
   }

   public override string? FindLastHolderDescription()
   {
      using(_family.Guard.HoldShared(CancellationToken.None)) return _lockFile.FindLastHolderDescription();
   }

   protected override IProcessLockHold? TryHold(string purpose, ProcessLockWait wait)
   {
      _family.SweepOnceInThisProcess();
      using(_family.Guard.HoldShared(wait.CancellationToken))
      {
         var lockFileHold = _lockFile.TryHold(purpose, wait);
         return lockFileHold == null ? null : new ProcessLockOfAFamilyHold(_lockFile, lockFileHold, _family.Guard);
      }
   }

   protected override string WhatItIs => $"the process lock named \"{_lockName}\" of the family in {_family.FullPath}";
}
