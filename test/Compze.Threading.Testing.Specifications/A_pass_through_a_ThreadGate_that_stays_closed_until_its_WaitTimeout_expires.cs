using Compze.Must;
using Compze.Threading.Exceptions;
using Compze.Threading.Tests.Infrastructure;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Testing.Specifications;

[Collection(nameof(NonParallelCollection))]
public class A_pass_through_a_ThreadGate_that_stays_closed_until_its_WaitTimeout_expires : UniversalTestBase
{
   readonly IThreadGate _gate = IThreadGate.NewClosed(WaitTimeout.Milliseconds(20), "gate");

   public A_pass_through_a_ThreadGate_that_stays_closed_until_its_WaitTimeout_expires() =>
      Invoking(() => _gate.AwaitPassThrough()).Must().Throw<ConditionWaitTimeoutException>();

   [XF] public void throws_a_ConditionWaitTimeoutException_and_is_counted_as_requested() => _gate.Requested.Must().Be(1);
   [XF] public void throws_a_ConditionWaitTimeoutException_and_is_no_longer_queued() => _gate.Queued.Must().Be(0);
   [XF] public void throws_a_ConditionWaitTimeoutException_and_has_not_passed_through() => _gate.Passed.Must().Be(0);
}
