using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Testing.Specifications.WithAnExhaustedThreadPool;

[Collection(nameof(NonParallelCollection))]
public class A_run_on_a_thread_pool_thread
{
   [XF] public async Task returns_the_result_of_a_call_that_needs_no_thread_pool_thread() =>
      (await Task.RunOnThreadPoolAsync(() => ExhaustedThreadPool.Run(() => 42))).Must().Be(42);

   [XF] public async Task leaves_no_thread_for_a_call_that_needs_one() =>
      await Task.RunOnThreadPoolAsync(() => { Invoking(() => ExhaustedThreadPool.Run(() => new QueuedWorkItem().AwaitRun(), LateCallTimeout.Short)).Must().Throw<TimeoutException>(); });
}
