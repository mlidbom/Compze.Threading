using Compze.Must;
using Compze.Threading.Exceptions;
using Compze.Threading.Specifications.IAwaitableCriticalSection_.Infrastructure;
using Compze.Threading.Specifications.TestInfrastructure;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.IAwaitableCriticalSection_.Async_condition_waits;

[Collection(nameof(NonParallelCollection))]
public class AwaitAsync : AsyncConditionWaitSpecification
{
   [IAwaitableCriticalSectionMatrix] public async Task completes_when_an_update_makes_the_condition_true()
   {
      var ready = false;
      var wait = CriticalSection.AwaitAsync(() => ready);
      wait.IsCompleted.Must().BeFalse();

      CriticalSection.Update(() => ready = true);
      await wait.WaitAsync(Patience);
   }

   [IAwaitableCriticalSectionMatrix] public async Task throws_AwaitingConditionTimeoutException_when_the_condition_stays_false() =>
      await InvokingAsync(() => CriticalSection.AwaitAsync(() => false, waitTimeout: WaitTimeout.Milliseconds(20)).WaitAsync(Patience))
           .Must().ThrowAsync<AwaitingConditionTimeoutException>();
}
