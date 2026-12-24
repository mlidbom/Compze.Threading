using Compze.Threading.Tasks;
using Compze.Threading.Tests.Infrastructure.SystemBX.ThreadingBX.TasksBX;
using Compze.Must;
using Compze.Threading.Testing;
using Compze.Threading.Tests.Infrastructure.Diagnostics;
using Compze.Threading.Specifications.TestInfrastructure;
using Compze.xUnitBDD;
using Xunit;

namespace Compze.Threading.Specifications.WithAnExhaustedThreadPool;

[Collection(nameof(NonParallelCollection))]
public class A_lazy_value
{
   [XF] public void Value_waits_for_the_other_threads_factory_and_returns_its_instance() => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
   {
      var initializing = IThreadGate.NewClosed(WaitTimeout.Seconds(15));
      var lazy = new LazyBX<object>(() => { initializing.AwaitPassThrough(); return new object(); });
      var first = Task.RunOnDedicatedThreadAsync(() => lazy.Value);
      initializing.AwaitQueueLengthEqualTo(1);

      var value = ABlockedCaller.CompletesAfter(() => lazy.Value, () => initializing.Open());
      first.ResultUnwrappingException().Must().ReferenceEqual(value);
   });
}
