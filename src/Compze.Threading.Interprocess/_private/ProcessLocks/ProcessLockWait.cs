using Compze.Threading.Tasks;
using Compze.Threading._internal;
using Compze.Threading.Interprocess._private.ProcessLocks.Queue;

namespace Compze.Threading.Interprocess._private.ProcessLocks;

///<summary>One take's place in line, deadline and pauses between tries. Leaving the wait releases its ticket.</summary>
sealed class ProcessLockWait : IDisposable
{
   static readonly TimeSpan TimeBetweenTries = TimeSpan.FromMilliseconds(50);
   static readonly TimeSpan TimeBetweenTriesToJoin = TimeSpan.FromMilliseconds(1);
   static bool UsesTickets => OperatingSystem.IsWindows() || OperatingSystem.IsLinux();

   readonly StartedWait _wait;
   ProcessLockTicket? _ticket;

   internal CancellationToken CancellationToken { get; }

   ProcessLockWait(WaitTimeout waitTimeout, CancellationToken cancellationToken)
   {
      _wait = StartedWait.Begin(waitTimeout);
      CancellationToken = cancellationToken;
   }

   ///<summary>The wait, begun: throws an <see cref="OperationCanceledException"/> if <paramref name="cancellationToken"/> is already cancelled.</summary>
   internal static ProcessLockWait Begin(WaitTimeout waitTimeout, CancellationToken cancellationToken)
   {
      cancellationToken.ThrowIfCancellationRequested();
      return new ProcessLockWait(waitTimeout, cancellationToken);
   }

   internal bool IsFirstInLine(string path)
   {
      if(!UsesTickets) return true;
      _ticket ??= ProcessLockTicket.TryJoin(path);
      return _ticket is { IsFirst: true };
   }

   public void Dispose() => _ticket?.Dispose();

   ///<summary>Pauses until the next try, and returns true: or returns false at once if the wait has ended. Throws an<br/>
   /// <see cref="OperationCanceledException"/> as soon as the wait is cancelled, mid-pause too, as it waits on the cancellation's handle.</summary>
   internal bool PausedUntilTheNextTry()
   {
      if(PauseBeforeTheNextTry() is not {} pause) return false;

      CancellationToken.WaitHandle.WaitOne(pause);
      CancellationToken.ThrowIfCancellationRequested();
      return true;
   }

   ///<summary>As <see cref="PausedUntilTheNextTry"/>, holding no thread while it pauses. Cancellation surfaces as the<br/>
   /// same <see cref="OperationCanceledException"/> as in the synchronous pause.</summary>
   internal async Task<bool> PausedUntilTheNextTryAsync()
   {
      if(PauseBeforeTheNextTry() is not {} pause) return false;

      await Task.Delay(pause, CancellationToken).caf(ConfigureAwaitOptions.SuppressThrowing);
      CancellationToken.ThrowIfCancellationRequested();
      return true;
   }

   TimeSpan? PauseBeforeTheNextTry()
   {
      if(_wait.HasExpired) return null;
      var joining = UsesTickets && _ticket == null;
      return _wait.TimeRemainingButNoMoreThan(joining ? TimeBetweenTriesToJoin : TimeBetweenTries);
   }
}
