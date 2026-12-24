using Compze.Must;
using Compze.Threading.Tests.Infrastructure;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Testing.Specifications.WithAnExhaustedThreadPool;

[Collection(nameof(NonParallelCollection))]
public class A_late_call
{
   readonly IThreadGate _gate = IThreadGate.NewClosed(WaitTimeout.Seconds(30));

   [XF] public void that_finishes_only_once_the_pool_is_released_fails_as_most_likely_needing_a_thread_pool_thread() =>
      MessageOfTheFailureOf(() => new QueuedWorkItem().AwaitRun(), LateCallTimeout.LongEnoughToFinish).Must().StartWith("The call most likely needs a thread-pool thread: it didn't finish within 00:00:01 while the thread pool was exhausted");

   [XF] public void that_finishes_with_the_pool_still_exhausted_fails_as_slow_without_needing_a_thread_pool_thread() =>
      MessageOfTheFailureOf(() => _gate.AwaitPassThrough(), LateCallTimeout.LongEnoughToFinish, onceLate: () => _gate.Open()).Must().StartWith("The call is slow, but needs no thread-pool thread: it didn't finish within 00:00:01 while the thread pool was exhausted");

   [XF] public void that_does_not_finish_once_the_pool_is_released_either_fails_as_not_finished()
   {
      try { MessageOfTheFailureOf(() => _gate.AwaitPassThrough(), LateCallTimeout.Short).Must().StartWith("The call hasn't finished: it didn't finish within 00:00:00.1000000 while the thread pool was exhausted"); }
      finally { _gate.Open(); }
   }

   [XF] public void that_throws_fails_with_its_exception_as_the_inner_exception()
   {
      var failure = new IntentionalSpecificationException();
      FailureOf(() =>
      {
         _gate.AwaitPassThrough();
         throw failure;
      }, LateCallTimeout.LongEnoughToFinish, onceLate: () => _gate.Open()).InnerException.Must().ReferenceEqual(failure);
   }

   static string MessageOfTheFailureOf(Action call, WaitTimeout timeout, Action? onceLate = null) => FailureOf(call, timeout, onceLate).Message;

   static TimeoutException FailureOf(Action call, WaitTimeout timeout, Action? onceLate = null) =>
      Invoking(() => ExhaustedThreadPool.Run(call, timeout, _ =>
      {
         onceLate?.Invoke();
         return () => "";
      })).Must().Throw<TimeoutException>().Which;
}
