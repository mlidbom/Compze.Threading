namespace Compze.Threading._internal;

///<summary>A condition's one timeout across every recheck. On a supplied clock the timer wakes the wait for a change,<br/>
/// leaving the lock acquisition, restoration and checks for abandonment on real time. Only the caller can cancel them.</summary>
readonly struct ConditionWait : IDisposable
{
   readonly Alarm? _alarm;
   readonly CancellationToken _caller;
   internal StartedWait RealTime { get; }
   internal CancellationToken WakeOnCancellationOrExpiry => _alarm?.WakeWhileWaiting() ?? _caller;
   bool HasExpired => _alarm?.Expired ?? RealTime.HasExpired;

   internal ConditionWait(WaitTimeout timeout, TimeProvider clock, CancellationToken cancellationToken)
   {
      _alarm = Alarm.StartIfNeeded(timeout, clock, cancellationToken);
      RealTime = StartedWait.Begin(_alarm == null ? timeout : WaitTimeout.Infinite);
      _caller = cancellationToken;
   }

   ///<summary>Evaluates <paramref name="condition"/>, reading whether the timeout has expired before it does: a wait times out only once<br/>
   /// it has found its condition false at an evaluation that began after its timeout expired. A timeout that expires during an evaluation<br/>
   /// that finds the condition false leaves the wait one more evaluation, at once, as a timeout that expires while the wait blocks does.</summary>
   internal Evaluation Evaluate(Func<bool> condition)
   {
      var expired = HasExpired;
      if(condition()) return Evaluation.Holds;
      return expired ? Evaluation.FalseAfterExpiry : Evaluation.FalseWithTimeLeft;
   }

   internal enum Evaluation
   {
      Holds,
      FalseWithTimeLeft,
      FalseAfterExpiry
   }

   ///<summary>The caller checks its original cancellation token after restoring any locks.</summary>
   internal bool WasWoken(OperationCanceledException wake) =>
      _alarm != null && _alarm.WasWoken(wake);

   public void Dispose() => _alarm?.Dispose();

   ///<summary>Only a positive finite wait on another clock needs a timer. The system clock uses the wait primitive's<br/>
   /// own timeout, which wakes a blocked thread even with no free thread-pool worker.</summary>
   sealed class Alarm : IDisposable
   {
      static readonly TimeSpan LongestTimer = TimeSpan.FromMilliseconds(uint.MaxValue - 1);
      readonly TimeProvider _clock;
      readonly long _beganAt;
      readonly TimeSpan _timeout;
      readonly CancellationToken _caller;
      CancellationTokenSource? _expiry;
      CancellationTokenSource? _wake;
      CancellationToken _waitingOn;
      TimeSpan Remaining => _timeout - _clock.GetElapsedTime(_beganAt);
      internal bool Expired => Remaining <= TimeSpan.Zero;

      internal static Alarm? StartIfNeeded(WaitTimeout timeout, TimeProvider clock, CancellationToken cancellationToken) =>
         clock == TimeProvider.System || timeout.IsInfinite || timeout.Value <= TimeSpan.Zero
            ? null
            : new Alarm(timeout, clock, cancellationToken);

      Alarm(WaitTimeout timeout, TimeProvider clock, CancellationToken cancellationToken)
      {
         _clock = clock;
         _beganAt = clock.GetTimestamp();
         _timeout = timeout.Value;
         _caller = cancellationToken;
      }

      ///<summary>Arm only once the wait must block. A timer can span at most <see cref="LongestTimer"/>.<br/>
      /// A wake-up after that much time checks the original budget again, even if the clock advanced months at once.</summary>
      internal CancellationToken WakeWhileWaiting() => _waitingOn = TokenForNextWait();

      CancellationToken TokenForNextWait()
      {
         if(_expiry is not { IsCancellationRequested: false })
         {
            DisposeTimer();
            var remaining = Remaining;
            if(remaining <= TimeSpan.Zero) return new CancellationToken(canceled: true);
            _expiry = new CancellationTokenSource(remaining > LongestTimer ? LongestTimer : remaining, _clock);
            if(_caller.CanBeCanceled) _wake = CancellationTokenSource.CreateLinkedTokenSource(_caller, _expiry.Token);
         }

         return Expired ? new CancellationToken(canceled: true) : (_wake ?? _expiry).Token;
      }

      internal bool WasWoken(OperationCanceledException wake) =>
         wake.CancellationToken == _waitingOn && _waitingOn.IsCancellationRequested;

      public void Dispose() => DisposeTimer();

      void DisposeTimer()
      {
         _wake?.Dispose();
         _expiry?.Dispose();
         _wake = null;
         _expiry = null;
      }
   }
}
