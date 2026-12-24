using Compze.Must;
using Compze.Threading.Tests.Infrastructure;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Testing.Specifications.WithAnExhaustedThreadPool;

[Collection(nameof(NonParallelCollection))]
public class A_call_that_finishes_in_time
{
   [XF] public void returns_its_result_to_the_caller() => ExhaustedThreadPool.Run(() => 42).Must().Be(42);

   [XF] public void runs_to_its_end_when_it_returns_nothing()
   {
      var ran = false;
      ExhaustedThreadPool.Run(() => { ran = true; });
      ran.Must().BeTrue();
   }

   [XF] public void throws_its_own_exception_to_the_caller()
   {
      var failure = new IntentionalSpecificationException();
      Invoking(() => ExhaustedThreadPool.Run(Fail)).Must().Throw<IntentionalSpecificationException>().Which.Must().ReferenceEqual(failure);

      void Fail() => throw failure;
   }

   [XF] public void runs_on_a_thread_outside_the_thread_pool() => ExhaustedThreadPool.Run(() => Thread.CurrentThread.IsThreadPoolThread).Must().BeFalse();

   [XF] public void runs_while_the_thread_pool_runs_no_work_item_and_one_queued_meanwhile_runs_afterwards()
   {
      var workItem = ExhaustedThreadPool.Run(() =>
      {
         var queued = new QueuedWorkItem();
         queued.RunsAtOnce().Must().BeFalse();
         return queued;
      });
      workItem.AwaitRun();
   }

   [XF] public void is_not_diagnosed()
   {
      var diagnosed = false;
      ExhaustedThreadPool.Run(() => {}, diagnoseLateCall: _ =>
      {
         diagnosed = true;
         return () => "";
      });
      diagnosed.Must().BeFalse();
   }
}
