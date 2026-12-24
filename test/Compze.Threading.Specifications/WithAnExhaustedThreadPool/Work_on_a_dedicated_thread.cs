using Compze.Threading.Tasks;
using Compze.Must;
using Compze.Threading.Testing;
using Compze.Threading.Tests.Infrastructure.Diagnostics;
using Compze.Threading.Specifications.TestInfrastructure;
using Compze.Threading.Tests.Infrastructure.SystemBX.ThreadingBX.TasksBX;
using Compze.xUnitBDD;
using Xunit;

namespace Compze.Threading.Specifications.WithAnExhaustedThreadPool;

[Collection(nameof(NonParallelCollection))]
public class Work_on_a_dedicated_thread
{
   [XF] public void RunOnDedicatedThreadAsync_runs_an_action_to_completion() => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
   {
      var caller = Environment.CurrentManagedThreadId;
      var worker = caller;
      Task.RunOnDedicatedThreadAsync(() => { worker = Environment.CurrentManagedThreadId; }).WaitUnwrappingException();
      worker.Must().NotBe(caller);
   });

   [XF] public void RunOnDedicatedThreadAsync_returns_the_functions_result_from_outside_the_pool() =>
      ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() => Task.RunOnDedicatedThreadAsync(() => Thread.CurrentThread.IsThreadPoolThread).ResultUnwrappingException()).Must().BeFalse();
}
