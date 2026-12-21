using Compze.Must;
using Compze.Threading.Interprocess.ResourceAccess;
using Compze.Threading.ResourceAccess;
using Compze.Threading.Specifications.IAwaitableCriticalSection_.Infrastructure;
using Compze.Threading.Tests.Infrastructure.FileSystem;
using Compze.xUnitBDD;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Compze.Threading.Specifications.IAwaitableCriticalSection_;

public class On_a_supplied_clock
{
   static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);
   readonly FakeTimeProvider _clock = new();

   [IAwaitableCriticalSectionMatrix] public async Task a_timeout_of_months_can_expire_in_one_advance()
   {
      using var factory = new IAwaitableCriticalSectionMatrixAttribute.Factory();
      var section = factory.Create(waitTimeout: new WaitTimeout(TimeSpan.FromDays(90)), clock: _clock);
      (await section.TryAwaitAsync(() => true)).Must().BeTrue();
      var wait = section.TryAwaitAsync(() => false);
      _clock.Advance(TimeSpan.FromDays(90));
      (await wait.WaitAsync(Patience)).Must().BeFalse();
   }

   [IAwaitableCriticalSectionMatrix] public async Task passing_the_range_of_one_timer_does_not_end_a_longer_wait()
   {
      using var factory = new IAwaitableCriticalSectionMatrixAttribute.Factory();
      var section = factory.Create(waitTimeout: new WaitTimeout(TimeSpan.FromDays(90)), clock: _clock);
      var rechecked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
      var afterSixtyDays = _clock.GetUtcNow().AddDays(60);
      var wait = section.TryAwaitAsync(() =>
      {
         if(_clock.GetUtcNow() >= afterSixtyDays) rechecked.TrySetResult();
         return false;
      });
      _clock.Advance(TimeSpan.FromDays(60));
      section.Update(() => {});
      await rechecked.Task.WaitAsync(Patience);
      wait.IsCompleted.Must().BeFalse();
      _clock.Advance(TimeSpan.FromDays(30));
      (await wait.WaitAsync(Patience)).Must().BeFalse();
   }

   [IAwaitableCriticalSectionMatrix] public async Task an_update_does_not_restart_the_budget()
   {
      using var factory = new IAwaitableCriticalSectionMatrixAttribute.Factory();
      var section = factory.Create(waitTimeout: WaitTimeout.Minutes(2), clock: _clock);
      var rechecked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
      var changed = false;
      var wait = section.TryUpdateWhenAsync(() =>
      {
         if(changed) rechecked.TrySetResult();
         return false;
      }, () => throw new InvalidOperationException());

      _clock.Advance(TimeSpan.FromMinutes(1));
      section.Update(() => changed = true);
      await rechecked.Task.WaitAsync(Patience);
      wait.IsCompleted.Must().BeFalse();
      _clock.Advance(TimeSpan.FromMinutes(1));
      (await wait.WaitAsync(Patience)).Must().BeFalse();
   }

   [IAwaitableCriticalSectionMatrix] public async Task a_synchronous_wait_wakes_at_expiry_and_checks_the_condition_again()
   {
      using var factory = new IAwaitableCriticalSectionMatrixAttribute.Factory();
      var section = factory.Create(clock: _clock);
      var began = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
      var due = _clock.GetUtcNow().AddMinutes(1);
      using var stop = new CancellationTokenSource(Patience);
      var wait = Task.Run(() => section.TryAwait(() =>
      {
         var reached = _clock.GetUtcNow() >= due;
         began.TrySetResult();
         return reached;
      }, stop.Token, WaitTimeout.Minutes(1)), stop.Token);

      await began.Task.WaitAsync(Patience);
      _clock.Advance(TimeSpan.FromMinutes(1));
      (await wait).Must().BeTrue();
   }

   [IAwaitableCriticalSectionMatrix] public void a_synchronous_wait_whose_timeout_expires_while_it_evaluates_its_condition_evaluates_it_once_more()
   {
      using var factory = new IAwaitableCriticalSectionMatrixAttribute.Factory();
      var section = factory.Create(clock: _clock);
      using var stop = new CancellationTokenSource(Patience);
      section.TryAwait(HoldsOnceTheMinuteItsFirstEvaluationTakesHasPassed(), stop.Token, WaitTimeout.Minutes(1)).Must().BeTrue();
   }

   [IAwaitableCriticalSectionMatrix] public async Task an_async_wait_whose_timeout_expires_while_it_evaluates_its_condition_evaluates_it_once_more()
   {
      using var factory = new IAwaitableCriticalSectionMatrixAttribute.Factory();
      var section = factory.Create(clock: _clock);
      (await section.TryAwaitAsync(HoldsOnceTheMinuteItsFirstEvaluationTakesHasPassed(), waitTimeout: WaitTimeout.Minutes(1)).WaitAsync(Patience)).Must().BeTrue();
   }

   [IAwaitableCriticalSectionMatrix] public async Task cancelling_a_timed_wait_reports_the_callers_token()
   {
      using var factory = new IAwaitableCriticalSectionMatrixAttribute.Factory();
      var section = factory.Create(clock: _clock);
      using var stop = new CancellationTokenSource();
      var wait = section.TryAwaitAsync(() => false, stop.Token, WaitTimeout.Minutes(1));
      await stop.CancelAsync();
      var failure = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => wait.WaitAsync(Patience));
      failure.CancellationToken.Must().Be(stop.Token);
   }

   [XF] public void omitting_the_lock_timeout_with_a_positional_null_still_uses_the_system_clock()
   {
      using var directory = new TemporaryDirectory();
      var monitor = IAwaitableMonitor.New(null);
      using var mutex = Interprocess.IAwaitableMutex.NewGlobal(directory.File("mutex"), null);
      using var shared = IAwaitableProcessShared.NewGlobal(directory.File("shared"), new List<int>(), null);
      using var stored = IInterprocessObject.NewGlobal(directory.File("values"), IInterprocessObjectSerializer.Json<List<int>>(), () => [], 1000, null);
      monitor.LockTimeout.Must().Be(LockTimeout.Default);
      mutex.LockTimeout.Must().Be(LockTimeout.Default);
      shared.CriticalSection.LockTimeout.Must().Be(LockTimeout.Default);
      stored.CriticalSection.LockTimeout.Must().Be(LockTimeout.Default);
   }

   [XF] public async Task each_kind_of_shared_resource_times_its_own_condition_waits()
   {
      using var directory = new TemporaryDirectory();
      var local = IAwaitableThreadShared.New(new List<int>(), _clock);
      using var shared = IAwaitableProcessShared.NewGlobal(directory.File("mutex"), new List<int>(), _clock);
      using var stored = IInterprocessObject.NewGlobal(directory.File("values"), IInterprocessObjectSerializer.Json<List<int>>(), () => [], 1000, _clock);
      IAwaitableShared<List<int>>[] resources = [local, shared, stored];
      foreach(var resource in resources)
      {
         var wait = resource.TryAwaitAsync(it => it.Count != 0, timeout: WaitTimeout.Minutes(1));
         _clock.Advance(TimeSpan.FromMinutes(1));
         (await wait.WaitAsync(Patience)).Must().BeFalse();
      }
   }

   ///<summary>A condition that holds once a minute has passed on the clock. Its first evaluation reads the clock, finds it false,<br/>
   /// and then advances the clock that minute: a wait timeout of a minute expires while the wait evaluates the condition.</summary>
   Func<bool> HoldsOnceTheMinuteItsFirstEvaluationTakesHasPassed()
   {
      var due = _clock.GetUtcNow().AddMinutes(1);
      return () =>
      {
         var holds = _clock.GetUtcNow() >= due;
         if(!holds) _clock.Advance(TimeSpan.FromMinutes(1));
         return holds;
      };
   }
}
