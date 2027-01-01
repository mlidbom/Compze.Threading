using Compze.Must;
using Compze.Threading.Exceptions;
using Compze.Threading.Tests.Infrastructure;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Testing.Specifications.Async;

[Collection(nameof(NonParallelCollection))]
public class An_async_pass_through_a_ThreadGate_that_stays_closed_until_its_WaitTimeout_expires : UniversalTestBase
{
   readonly IThreadGate _gate = IThreadGate.NewClosed(WaitTimeout.Milliseconds(20), "gate");

   protected override async Task InitializeAsyncInternal()
   {
      await base.InitializeAsyncInternal();
      await InvokingAsync(() => _gate.AwaitPassThroughAsync()).Must().ThrowAsync<ConditionWaitTimeoutException>();
   }

   [XF] public void throws_a_ConditionWaitTimeoutException_and_is_counted_as_requested() => _gate.Requested.Must().Be(1);
   [XF] public void throws_a_ConditionWaitTimeoutException_and_is_no_longer_queued() => _gate.Queued.Must().Be(0);
   [XF] public void throws_a_ConditionWaitTimeoutException_and_has_not_passed_through() => _gate.Passed.Must().Be(0);
}
