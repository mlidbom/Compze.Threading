using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Testing.Specifications.WithAnExhaustedThreadPool;

[Collection(nameof(NonParallelCollection))]
public class A_run
{
   [XF] public async Task started_on_a_thread_pool_thread_returns_the_result_of_a_call_that_needs_no_thread_pool_thread() =>
      (await Task.RunOnThreadPoolAsync(() => ExhaustedThreadPool.Run(() => 42))).Must().Be(42);

   [XF] public async Task started_on_a_thread_pool_thread_leaves_no_thread_for_a_call_that_needs_one() =>
      await Task.RunOnThreadPoolAsync(RunACallThatNeedsAThreadPoolThread);

   [XF] public async Task started_on_a_thread_outside_the_pool_leaves_no_thread_for_a_call_that_needs_one() =>
      await Task.RunOnDedicatedThreadAsync(RunACallThatNeedsAThreadPoolThread);

   static void RunACallThatNeedsAThreadPoolThread() =>
      Invoking(() => ExhaustedThreadPool.Run(() => new QueuedWorkItem().AwaitRun(), LateCallTimeout.Short)).Must().Throw<TimeoutException>();
}
