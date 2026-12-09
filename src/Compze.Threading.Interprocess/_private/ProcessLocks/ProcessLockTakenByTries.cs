using Compze.Threading.Tasks;

namespace Compze.Threading.Interprocess._private.ProcessLocks;

///<summary>An <see cref="IProcessLock"/> whose takes try to hold it, pausing between tries as <see cref="ProcessLockWait"/> paces them, until a try<br/>
/// holds it or the wait ends. What the lock is underneath gives the try, and what its last holder wrote: a file of its own, as<br/>
/// <see cref="IProcessLock.New"/> makes, or a lock of an <see cref="IProcessLockFamily"/>.</summary>
abstract class ProcessLockTakenByTries : IProcessLock
{
   //review-naming: ProcessLockTakenByTries, for what IProcessLock.New's lock and a family's lock share: their four takes.

   const string Kind = "process lock";

   public IProcessLockHold? TryTake(string purpose, WaitTimeout waitTimeout, CancellationToken cancellationToken = default)
   {
      ProcessLockArguments.AssertIsAPurpose(purpose, Kind);
      var wait = ProcessLockWait.Begin(waitTimeout, cancellationToken);
      do
      {
         var hold = TryHold(HoldersDescription.OfThisProcessHoldingItFor(purpose), cancellationToken);
         if(hold != null) return hold;
      } while(wait.PausedUntilTheNextTry());

      return null;
   }

   public async Task<IProcessLockHold?> TryTakeAsync(string purpose, WaitTimeout waitTimeout, CancellationToken cancellationToken = default)
   {
      ProcessLockArguments.AssertIsAPurpose(purpose, Kind);
      var wait = ProcessLockWait.Begin(waitTimeout, cancellationToken);
      do
      {
         var hold = TryHold(HoldersDescription.OfThisProcessHoldingItFor(purpose), cancellationToken);
         if(hold != null) return hold;
      } while(await wait.PausedUntilTheNextTryAsync().caf());

      return null;
   }

   public IProcessLockHold Take(string purpose, WaitTimeout waitTimeout, CancellationToken cancellationToken = default) =>
      TryTake(purpose, waitTimeout, cancellationToken) ?? throw GaveUpWaiting(purpose, waitTimeout);

   public async Task<IProcessLockHold> TakeAsync(string purpose, WaitTimeout waitTimeout, CancellationToken cancellationToken = default) =>
      await TryTakeAsync(purpose, waitTimeout, cancellationToken).caf() ?? throw GaveUpWaiting(purpose, waitTimeout);

   public abstract string? LastHoldersDescription();

   ///<summary>One try to take the lock, at once: the hold, with <paramref name="holdersDescription"/> written where those who wait read it, or null<br/>
   /// if another holder holds the lock. <paramref name="cancellationToken"/> cancels what the try itself may wait for, if anything.</summary>
   protected abstract IProcessLockHold? TryHold(string holdersDescription, CancellationToken cancellationToken);

   ///<summary>The lock, as a take that gives up names it, such as <c>the process lock C:\locks\hub.lock</c>.</summary>
   protected abstract string WhatItIs { get; }

   TimeoutException GaveUpWaiting(string purpose, WaitTimeout waitTimeout) =>
      new($"Gave up after {waitTimeout} waiting to take {WhatItIs} for {purpose}. It is held {LastHoldersDescription() ?? "by a holder that hasn't yet written what for"}.");
}
