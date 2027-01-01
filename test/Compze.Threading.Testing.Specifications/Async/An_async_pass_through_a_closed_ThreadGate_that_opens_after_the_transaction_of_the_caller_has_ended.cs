using System.Transactions;
using Compze.Must;
using Compze.Threading.Tests.Infrastructure;
using Compze.xUnitBDD;
using Xunit;

namespace Compze.Threading.Testing.Specifications.Async;

[Collection(nameof(NonParallelCollection))]
public class An_async_pass_through_a_closed_ThreadGate_that_opens_after_the_transaction_of_the_caller_has_ended : UniversalTestBase
{
   readonly IThreadGate _gate = IThreadGate.NewClosed(WaitTimeout.Seconds(30), "gate");

   protected override async Task InitializeAsyncInternal()
   {
      await base.InitializeAsyncInternal();

      Task pass;
      using(var scope = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted }, TransactionScopeAsyncFlowOption.Enabled))
      {
         pass = _gate.AwaitPassThroughAsync();
         scope.Complete();
      }

      _gate.Open();
      await pass.WaitAsync(TimeSpan.FromSeconds(10));
   }

   [XF] public void has_a_ThreadSnapshot_with_the_IsolationLevel_of_that_transaction() => (_gate.PassedThrough.Single().Transaction?.IsolationLevel).Must().Be(IsolationLevel.ReadCommitted);
}
