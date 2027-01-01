using System.Transactions;
using Compze.Must;
using Compze.Threading.Tests.Infrastructure;
using Compze.xUnitBDD;
using Xunit;

namespace Compze.Threading.Testing.Specifications.Async;

[Collection(nameof(NonParallelCollection))]
public class An_async_pass_through_an_open_ThreadGate : UniversalTestBase
{
   readonly IThreadGate _gate = IThreadGate.NewOpen(WaitTimeout.Seconds(30), "gate");

   ThreadSnapshot ThreadSnapshot => _gate.PassedThrough.Single();

   public class within_a_transaction : An_async_pass_through_an_open_ThreadGate
   {
      protected override async Task InitializeAsyncInternal()
      {
         await base.InitializeAsyncInternal();
         using var scope = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted }, TransactionScopeAsyncFlowOption.Enabled);
         await _gate.AwaitPassThroughAsync();
      }

      [XF] public void has_a_ThreadSnapshot_with_the_IsolationLevel_of_the_transaction() => (ThreadSnapshot.Transaction?.IsolationLevel).Must().Be(IsolationLevel.ReadCommitted);
   }

   public class within_a_disposed_transaction : An_async_pass_through_an_open_ThreadGate
   {
      protected override async Task InitializeAsyncInternal()
      {
         await base.InitializeAsyncInternal();
         var transaction = new CommittableTransaction();
         using var scope = new TransactionScope(transaction, TransactionScopeAsyncFlowOption.Enabled);
         transaction.Dispose();
         await _gate.AwaitPassThroughAsync();
      }

      [XF] public void succeeds() => _gate.Passed.Must().Be(1);
      [XF] public void has_a_ThreadSnapshot_without_a_transaction() => ThreadSnapshot.Transaction.Must().BeNull();
   }

   public class within_a_completed_TransactionScope_that_has_a_transaction : An_async_pass_through_an_open_ThreadGate
   {
      protected override async Task InitializeAsyncInternal()
      {
         await base.InitializeAsyncInternal();
         using var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled);
         scope.Complete();
         await _gate.AwaitPassThroughAsync();
      }

      [XF] public void succeeds() => _gate.Passed.Must().Be(1);
      [XF] public void has_a_ThreadSnapshot_without_a_transaction() => ThreadSnapshot.Transaction.Must().BeNull();
   }

   public class within_a_completed_TransactionScope_that_has_no_transaction : An_async_pass_through_an_open_ThreadGate
   {
      protected override async Task InitializeAsyncInternal()
      {
         await base.InitializeAsyncInternal();
         using var scope = new TransactionScope(TransactionScopeOption.Suppress, TransactionScopeAsyncFlowOption.Enabled);
         scope.Complete();
         await _gate.AwaitPassThroughAsync();
      }

      [XF] public void succeeds() => _gate.Passed.Must().Be(1);
      [XF] public void has_a_ThreadSnapshot_without_a_transaction() => ThreadSnapshot.Transaction.Must().BeNull();
   }
}
