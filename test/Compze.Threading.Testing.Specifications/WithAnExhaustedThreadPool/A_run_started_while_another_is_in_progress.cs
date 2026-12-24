using Compze.Must;
using Compze.Threading.Tasks;
using Compze.Threading.Tests.Infrastructure.SystemBX.ThreadingBX.TasksBX;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Testing.Specifications.WithAnExhaustedThreadPool;

///<summary>The run in progress waits for the other to fail, so it would be late if the other waited for its turn instead.</summary>
[Collection(nameof(NonParallelCollection))]
public class A_run_started_while_another_is_in_progress
{
   [XF] public void from_another_thread_fails_at_once_and_leaves_the_pool_exhausted_for_the_run_in_progress() =>
      FailsAndLeavesTheRunInProgressUnharmed(() => Task.RunOnDedicatedThreadAsync(StartAnotherRun).WaitUnwrappingException());

   [XF] public void from_the_call_itself_fails_at_once_and_leaves_the_pool_exhausted_for_the_run_in_progress() =>
      FailsAndLeavesTheRunInProgressUnharmed(StartAnotherRun);

   [XF] public void from_the_diagnosis_of_a_late_call_fails_at_once_and_leaves_the_pool_exhausted_for_the_run_in_progress()
   {
      var gate = IThreadGate.NewClosed(WaitTimeout.Seconds(30));
      Invoking(() => ExhaustedThreadPool.Run(() => { gate.AwaitPassThrough(); }, LateCallTimeout.Short, _ =>
      {
         StartAnotherRun();
         var poolIsStillExhausted = !new QueuedWorkItem().RunsAtOnce();
         gate.Open();
         return () => $"The pool is still exhausted: {poolIsStillExhausted}";
      })).Must().Throw<TimeoutException>().Which.Message.Must().Contain("The pool is still exhausted: True");
   }

   [XF] public void fails_at_once_also_while_a_late_call_may_still_finish_after_the_pools_release()
   {
      var otherRunFailed = false;
      Invoking(() => ExhaustedThreadPool.Run(() =>
      {
         new QueuedWorkItem().AwaitRun();
         StartAnotherRun();
         otherRunFailed = true;
      }, LateCallTimeout.LongEnoughToFinish)).Must().Throw<TimeoutException>();
      otherRunFailed.Must().BeTrue();
   }

   static void FailsAndLeavesTheRunInProgressUnharmed(Action startAnotherRun)
   {
      var limitsBefore = ThreadPoolLimits.Current;
      ExhaustedThreadPool.Run(() =>
      {
         startAnotherRun();
         new QueuedWorkItem().RunsAtOnce().Must().BeFalse();
         return 42;
      }).Must().Be(42);
      ThreadPoolLimits.Current.Must().DeepEqual(limitsBefore);
   }

   static void StartAnotherRun() =>
      Invoking(() => ExhaustedThreadPool.Run(() => {})).Must().Throw<InvalidOperationException>().Which.Message.Must().Contain("must not run in parallel with any other test");
}
