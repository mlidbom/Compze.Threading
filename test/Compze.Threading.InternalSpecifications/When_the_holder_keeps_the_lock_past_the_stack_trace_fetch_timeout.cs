using Compze.Must;
using Compze.Threading._internal;
using Compze.Threading.Exceptions;
using Compze.Threading.Interprocess;
using Compze.Threading.Tests.Infrastructure.FileSystem;
using Compze.Threading.Tests.Infrastructure.Threading;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.InternalSpecifications;

public class When_the_holder_keeps_the_lock_past_the_stack_trace_fetch_timeout
{
   [XF] public void a_monitor_reports_the_fetch_timeout() => AssertFetchTimeout(IMonitor.New(LockTimeout.Zero));

   [XF] public void an_awaitable_monitor_reports_the_fetch_timeout() => AssertFetchTimeout(IAwaitableMonitor.New(LockTimeout.Zero));

   [XF] public void a_local_mutex_reports_the_fetch_timeout()
   {
      using var mutex = IMutex.NewLocal(Guid.NewGuid().ToString(), LockTimeout.Zero);
      AssertFetchTimeout(mutex);
   }

   [XF] public void a_global_mutex_reports_the_fetch_timeout()
   {
      using var mutex = IMutex.NewGlobal(Guid.NewGuid().ToString(), LockTimeout.Zero);
      AssertFetchTimeout(mutex);
   }

   [XF] public void an_awaitable_mutex_reports_the_fetch_timeout()
   {
      using var directory = new TemporaryDirectory();
      using var mutex = IAwaitableMutex.NewGlobal(directory.File("mutex"), LockTimeout.Zero);
      AssertFetchTimeout(mutex);
   }

   static void AssertFetchTimeout(ICriticalSection section) => AssertFetchTimeout((ILockInternals)section, () => section.TakeLock());

   static void AssertFetchTimeout(IAwaitableCriticalSection section) => AssertFetchTimeout((ILockInternals)section, () => section.TakeUpdateLock());

   static void AssertFetchTimeout(ILockInternals diagnostics, Func<IDisposable> takeLock)
   {
      var timeout = WaitTimeout.Milliseconds(50);
      diagnostics.SetStackTraceFetchTimeout(timeout);
      using var holder = new LockHeldOnAnotherThread(takeLock);
      var exception = Invoking(() => takeLock().Dispose()).Must().Throw<LockTimeoutException>().Which;
      exception.Message.Must().Contain($"Failed to get blocking thread stack trace. Timed out after: {timeout}");
   }
}
