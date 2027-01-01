using System.Transactions;
using Compze.Must;
using Compze.Threading.Tests.Infrastructure;
using Compze.xUnitBDD;
using Xunit;

namespace Compze.Threading.Testing.Specifications;

[Collection(nameof(NonParallelCollection))]
public class A_pass_through_an_open_ThreadGate : UniversalTestBase
{
   readonly IThreadGate _gate = IThreadGate.NewOpen(WaitTimeout.Seconds(30), "gate");

   ThreadSnapshot ThreadSnapshot => _gate.PassedThrough.Single();

   public class without_an_ambient_transaction : A_pass_through_an_open_ThreadGate
   {
      public without_an_ambient_transaction() => _gate.AwaitPassThrough();

      [XF] public void has_a_ThreadSnapshot_without_a_transaction() => ThreadSnapshot.Transaction.Must().BeNull();
   }

   public class within_a_transaction : A_pass_through_an_open_ThreadGate
   {
      public within_a_transaction()
      {
         using var scope = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted });
         _gate.AwaitPassThrough();
      }

      [XF] public void has_a_ThreadSnapshot_with_the_IsolationLevel_of_the_transaction() => (ThreadSnapshot.Transaction?.IsolationLevel).Must().Be(IsolationLevel.ReadCommitted);
   }

   public class within_a_transaction_that_has_been_rolled_back : A_pass_through_an_open_ThreadGate
   {
      public within_a_transaction_that_has_been_rolled_back()
      {
         using var scope = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted });
         Transaction.Current!.Rollback();
         _gate.AwaitPassThrough();
      }

      [XF] public void has_a_ThreadSnapshot_with_the_IsolationLevel_of_the_transaction() => (ThreadSnapshot.Transaction?.IsolationLevel).Must().Be(IsolationLevel.ReadCommitted);
   }

   public class within_a_disposed_transaction : A_pass_through_an_open_ThreadGate
   {
      public within_a_disposed_transaction()
      {
         var transaction = new CommittableTransaction();
         using var scope = new TransactionScope(transaction);
         transaction.Dispose();
         _gate.AwaitPassThrough();
      }

      [XF] public void succeeds() => _gate.Passed.Must().Be(1);
      [XF] public void has_a_ThreadSnapshot_without_a_transaction() => ThreadSnapshot.Transaction.Must().BeNull();
   }

   public class within_a_completed_TransactionScope_that_has_a_transaction : A_pass_through_an_open_ThreadGate
   {
      public within_a_completed_TransactionScope_that_has_a_transaction()
      {
         using var scope = new TransactionScope(TransactionScopeOption.Required);
         scope.Complete();
         _gate.AwaitPassThrough();
      }

      [XF] public void succeeds() => _gate.Passed.Must().Be(1);
      [XF] public void has_a_ThreadSnapshot_without_a_transaction() => ThreadSnapshot.Transaction.Must().BeNull();
   }

   public class within_a_completed_TransactionScope_that_has_no_transaction : A_pass_through_an_open_ThreadGate
   {
      public within_a_completed_TransactionScope_that_has_no_transaction()
      {
         using var scope = new TransactionScope(TransactionScopeOption.Suppress);
         scope.Complete();
         _gate.AwaitPassThrough();
      }

      [XF] public void succeeds() => _gate.Passed.Must().Be(1);
      [XF] public void has_a_ThreadSnapshot_without_a_transaction() => ThreadSnapshot.Transaction.Must().BeNull();
   }
}
