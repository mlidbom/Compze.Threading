using Compze.Threading.Interprocess._private.ProcessLocks;

namespace Compze.Threading.Interprocess;

public partial interface IProcessLock
{
   private sealed class ProcessLock : ProcessLockTakenByTries
   {
      readonly ProcessLockFile _lockFile;

      internal ProcessLock(FileInfo file)
      {
         ProcessLockArguments.AssertTheFolderExists(file, "process lock");
         _lockFile = ProcessLockFile.Of(file);
      }

      public override string? LastHoldersDescription() => _lockFile.LastHoldersDescription();

      protected override IProcessLockHold? TryHold(string holdersDescription, CancellationToken cancellationToken) => _lockFile.TryHold(holdersDescription);

      protected override string WhatItIs => $"the process lock {_lockFile.LockFilePath}";
   }
}
