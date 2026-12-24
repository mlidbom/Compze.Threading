using Compze.Threading.Tasks;
using Compze.Threading.Tests.Infrastructure.SystemBX.ThreadingBX.TasksBX;
using Compze.Must;
using Compze.Threading.Tests.Infrastructure.Diagnostics;
using Compze.Threading.Specifications.TestInfrastructure;
using Compze.Threading.Testing;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;
using Xunit;

namespace Compze.Threading.Specifications.WithAnExhaustedThreadPool;

[Collection(nameof(NonParallelCollection))]
public class A_testing_task_runner
{
   [XF] public void Start_runs_a_synchronous_actor_on_a_dedicated_thread()
   {
      using var runner = TestingTaskRunner.Create(TimeSpan.FromSeconds(15));
      var finished = IThreadGate.NewOpen(WaitTimeout.Seconds(15));
      var onPool = true;
      ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
      {
         runner.Start(() =>
         {
            onPool = Thread.CurrentThread.IsThreadPoolThread;
            finished.AwaitPassThrough();
         });
         finished.AwaitPassedThroughCountEqualTo(1);
      });

      onPool.Must().BeFalse();
   }

   [XF] public void Dispose_finishes_after_a_dedicated_actor_returns()
   {
      var finished = false;
      ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
      {
         var disposer = Thread.CurrentThread;
         using var runner = TestingTaskRunner.Create(TimeSpan.FromSeconds(15));
         runner.Start(() =>
         {
            SpinWait.SpinUntil(() => disposer.ThreadState.HasFlag(ThreadState.WaitSleepJoin), TimeSpan.FromSeconds(5)).Must().BeTrue();
            finished = true;
         });
      });
      finished.Must().BeTrue();
   }

   [XF] public void Dispose_rethrows_the_original_actor_exception()
   {
      var failure = new InvalidOperationException("actor failure");
      ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
      {
         var runner = TestingTaskRunner.Create(TimeSpan.FromSeconds(15));
         runner.Start(Fail);
         var thrown = Record.Exception(runner.Dispose);
         Assert.Same(failure, thrown);

         void Fail() => throw failure;
      });
   }

   [XF] public void Dispose_throws_both_failures_in_the_order_they_failed_during_its_wait_even_when_the_first_to_fail_was_registered_last()
   {
      var firstFailure = new InvalidOperationException("first failure");
      var laterFailure = new FormatException("later failure");
      var thrown = ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
      {
         var runner = TestingTaskRunner.Create(TimeSpan.FromSeconds(15));
         var disposer = Thread.CurrentThread;
         var aboutToDispose = IThreadGate.NewOpen(WaitTimeout.Seconds(15));
         var releaseFirstRegistered = IThreadGate.NewClosed(WaitTimeout.Seconds(15));
         runner.Start(FailAfterRelease);
         var firstToFail = runner.RunAsync(FailOnceDisposeWaits);
         var releaser = Task.RunOnDedicatedThreadAsync(() =>
         {
            try { firstToFail.WaitUnwrappingException(); }
            catch(InvalidOperationException failure) when(failure == firstFailure) {}
            finally { releaseFirstRegistered.Open(); }
         });
         aboutToDispose.AwaitPassThrough();
         try { return Record.Exception(runner.Dispose); }
         finally { releaser.WaitUnwrappingException(); }

         void FailAfterRelease()
         {
            releaseFirstRegistered.AwaitPassThrough();
            throw laterFailure;
         }

         void FailOnceDisposeWaits()
         {
            aboutToDispose.AwaitPassedThroughCountEqualTo(1);
            SpinWait.SpinUntil(() => disposer.ThreadState.HasFlag(ThreadState.WaitSleepJoin), TimeSpan.FromSeconds(5)).Must().BeTrue();
            throw firstFailure;
         }
      });

      Assert.IsType<AggregateException>(thrown).InnerExceptions.Must(it => it.SequenceEqual(new Exception[] { firstFailure, laterFailure }));
   }

   [XF] public async Task Dispose_propagates_an_actors_original_cancellation()
   {
      using var cancellation = new CancellationTokenSource();
      await cancellation.CancelAsync();
      Exception? cancellationFromActor = null;
      var cancellationFromDispose = await Record.ExceptionAsync(async () =>
      {
         var runner = TestingTaskRunner.Create(Timeout.InfiniteTimeSpan);
         try
         {
            var actor = runner.RunAsync(() => Task.FromCanceled(cancellation.Token));
            cancellationFromActor = await Record.ExceptionAsync(() => actor);
         }
         finally
         {
            ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(runner.Dispose);
         }
      });

      Assert.IsAssignableFrom<OperationCanceledException>(cancellationFromActor).CancellationToken.Must().Be(cancellation.Token);
      Assert.IsAssignableFrom<OperationCanceledException>(cancellationFromDispose).CancellationToken.Must().Be(cancellation.Token);
   }

   [XF] public void Dispose_accepts_a_timeout_longer_than_a_single_native_wait()
   {
      using var runner = TestingTaskRunner.Create(TimeSpan.FromDays(40));
      runner.Start(() => {});
      ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(runner.Dispose);
   }

   [XF] public void Dispose_times_out_while_a_synchronous_actor_is_still_running()
   {
      var release = IThreadGate.NewClosed(WaitTimeout.Seconds(30));
      var runner = TestingTaskRunner.Create(TimeSpan.FromMilliseconds(50));
      var actor = runner.RunAsync(() => { release.AwaitPassThrough(); });
      try
      {
         release.AwaitQueueLengthEqualTo(1);
         ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() => Invoking(runner.Dispose).Must().Throw<TimeoutException>());
      }
      finally
      {
         release.Open();
         actor.WaitUnwrappingException();
         runner.Dispose();
      }
   }
}
