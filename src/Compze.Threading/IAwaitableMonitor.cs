namespace Compze.Threading;

///<summary>An in-process <see cref="IAwaitableCriticalSection"/> backed by a monitor. Threads blocked in condition-wait methods are woken when an update lock is released.</summary>
public partial interface IAwaitableMonitor : IAwaitableCriticalSection
{
   ///<summary>Returns a new <see cref="IAwaitableMonitor"/> using default timeouts.</summary>
   public static IAwaitableMonitor WithDefaultTimeout() => New();

   ///<summary>Returns a new <see cref="IAwaitableMonitor"/> using the supplied timeouts. Uses <see cref="LockTimeout.Default"/> and <see cref="WaitTimeout.Default"/> for null parameters.</summary>
   public static IAwaitableMonitor New(LockTimeout? lockTimeout = null, WaitTimeout? waitTimeout = null) => new AwaitableMonitor(lockTimeout, waitTimeout);

   ///<summary>Times condition waits with <paramref name="clock"/>. Taking or restoring a lock always uses real time.</summary>
   [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)] // A positional null or default still selects the original lock timeout overload.
   public static IAwaitableMonitor New(TimeProvider clock, LockTimeout? lockTimeout = null, WaitTimeout? waitTimeout = null)
   {
      ArgumentNullException.ThrowIfNull(clock);
      return clock == TimeProvider.System ? New(lockTimeout, waitTimeout) : new MonitorWithClock(clock, lockTimeout, waitTimeout);
   }

   ///<summary>Only a monitor using another clock pays for the reference to it.</summary>
   private sealed class MonitorWithClock(TimeProvider clock, LockTimeout? lockTimeout, WaitTimeout? waitTimeout) : AwaitableMonitor(lockTimeout, waitTimeout)
   {
      protected override TimeProvider Clock { get; } = clock;
   }

   ///<summary>Returns a new <see cref="IMonitor"/> using the supplied <paramref name="timeout"/>. Uses <see cref="LockTimeout.Default"/> if <paramref name="timeout"/> is null.</summary>
   internal static IMonitor NewIMonitor(LockTimeout? timeout = null) => new AwaitableMonitor(timeout, null);
}
