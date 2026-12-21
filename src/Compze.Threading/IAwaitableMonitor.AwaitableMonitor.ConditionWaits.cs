using Compze.Threading._internal;
using Compze.Threading.Tasks._private;

namespace Compze.Threading;

public partial interface IAwaitableMonitor
{
   partial class AwaitableMonitor
   {
      bool TryEnterWhen(Func<bool> condition, WaitTimeout waitTimeout, LockTimeout lockTimeout, CancellationToken cancellationToken)
      {
         using var wait = new ConditionWait(waitTimeout, Clock, cancellationToken);
         Enter(lockTimeout, cancellationToken);
         while(true)
         {
            Task? nextUpdate;
            var evaluationLock = _readLock;
            try
            {
               var evaluation = wait.Evaluate(condition);
               if(evaluation == ConditionWait.Evaluation.Holds) return true;
               cancellationToken.ThrowIfCancellationRequested();
               nextUpdate = evaluation == ConditionWait.Evaluation.FalseAfterExpiry ? null : NextUpdateAsync();
            }
            catch
            {
               evaluationLock.Dispose();
               throw;
            }

            evaluationLock.Dispose();
            if(nextUpdate == null) return false;
            var callerLocks = SuspendCallerLocks();
            try { nextUpdate.WaitUntilCompletedOrCancelled(wait.RealTime.TimeRemaining, wait.WakeOnCancellationOrExpiry); }
            catch(OperationCanceledException wake) when(wait.WasWoken(wake)) {} // Restore the caller's locks before reporting cancellation or rechecking on expiry.
            catch(Exception failure)
            {
               callerLocks?.Restore(this, lockTimeout, failure is ThreadInterruptedException, cancellationToken);
               throw;
            }
            callerLocks?.Restore(this, lockTimeout, interrupted: false, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();
            Enter(lockTimeout, cancellationToken);
         }
      }

      SuspendedCallerLocks? SuspendCallerLocks()
      {
         if(!_monitor.IsHeldByTheCurrentThread) return null;

         var callerReadLock = _readLock;
         var callerUpdateLock = _updateLock;
         _readLock = new ReadLock(this);
         _updateLock = new UpdateLock(this);
         var callerLevels = _monitor.ReleaseAllLevels();
         return new SuspendedCallerLocks(callerReadLock, callerUpdateLock, callerLevels);
      }

      ///<summary>The task the next update-lock release completes. Called while holding the lock, so no update can come between an evaluation of<br/>
      /// a condition that found it false and the wait for the next update.</summary>
      Task NextUpdateAsync()
      {
         var nextUpdate = Volatile.Read(ref _nextUpdate);
         if(nextUpdate != null) return nextUpdate.Task;
         nextUpdate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
         Volatile.Write(ref _nextUpdate, nextUpdate);
         return nextUpdate.Task;
      }

      ///<summary>A live update scope notifies under the lock. A lost update scope still notifies when it unwinds, even though its thread<br/>
      /// no longer holds the lock. Exactly one of them takes each pending notification and completes it.</summary>
      void NotifyWaitersAboutUpdate()
      {
         if(Volatile.Read(ref _nextUpdate) != null)
            Interlocked.Exchange(ref _nextUpdate, null)?.SetResult();
      }
   }
}
