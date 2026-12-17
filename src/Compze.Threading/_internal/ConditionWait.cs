namespace Compze.Threading._internal;

///<summary>A condition's one timeout across every recheck. On a supplied clock the timer wakes the wait for a change,<br/>
/// leaving the lock acquisition, restoration and checks for abandonment on real time. Only the caller can cancel them.</summary>
readonly struct ConditionWait : IDisposable
{
   readonly Alarm? _alarm;
   internal StartedWait RealTime { get; }
   internal CancellationToken WakeOnCancellationOrExpiry { get; }
   internal bool HasExpired => _alarm?.Expired ?? RealTime.HasExpired;

   internal ConditionWait(WaitTimeout timeout, TimeProvider clock, CancellationToken cancellationToken)
   {
      _alarm = Alarm.StartIfNeeded(timeout, clock, cancellationToken);
      RealTime = StartedWait.Begin(_alarm == null ? timeout : WaitTimeout.Infinite);
      WakeOnCancellationOrExpiry = _alarm?.Wake ?? cancellationToken;
   }

   ///<summary>The caller checks its original cancellation token after restoring any locks.</summary>
   internal bool WasWoken(OperationCanceledException wake) =>
      _alarm != null && wake.CancellationToken == _alarm.Wake && _alarm.Wake.IsCancellationRequested;

   public void Dispose() => _alarm?.Dispose();

   ///<summary>Only a positive finite wait on another clock needs a timer. The system clock uses the wait primitive's<br/>
   /// own timeout, which wakes a blocked thread even with no free thread-pool worker.</summary>
   sealed class Alarm : IDisposable
   {
      readonly CancellationTokenSource _expiry;
      readonly CancellationTokenSource? _wake;
      internal CancellationToken Wake => (_wake ?? _expiry).Token;
      internal bool Expired => _expiry.IsCancellationRequested;

      internal static Alarm? StartIfNeeded(WaitTimeout timeout, TimeProvider clock, CancellationToken cancellationToken) =>
         clock == TimeProvider.System || timeout.IsInfinite || timeout.Value <= TimeSpan.Zero
            ? null
            : new Alarm(timeout, clock, cancellationToken);

      Alarm(WaitTimeout timeout, TimeProvider clock, CancellationToken cancellationToken)
      {
         _expiry = new CancellationTokenSource(timeout.Value, clock);
         if(cancellationToken.CanBeCanceled) _wake = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _expiry.Token);
      }

      public void Dispose()
      {
         _wake?.Dispose();
         _expiry.Dispose();
      }
   }
}
