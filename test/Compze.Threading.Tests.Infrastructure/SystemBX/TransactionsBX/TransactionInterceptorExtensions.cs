using System.Transactions;

namespace Compze.Threading.Tests.Infrastructure.SystemBX.TransactionsBX;

///<summary>Making a transaction fail, for specifications of what code does when the transaction it runs in fails.</summary>
public static class TransactionInterceptorExtensions
{
   ///<summary>Has this transaction roll back with <paramref name="exception"/> when it prepares to commit, so that completing its scope throws<br/>
   /// a <see cref="TransactionAbortedException"/>.</summary>
   ///<remarks>Compze.Internals.SystemCE's FailOnPrepare adds a task that throws <paramref name="exception"/> to the participant it keeps for each<br/>
   /// transaction. This enlists a participant of its own that rolls the transaction back with it: the same outcome, without that machinery.</remarks>
   public static void FailOnPrepare(this Transaction @this, Exception? exception = null) =>
      @this.EnlistVolatile(new ParticipantThatFailsOnPrepare(exception ?? new Exception($"{nameof(TransactionInterceptorExtensions)}.{nameof(FailOnPrepare)}")), EnlistmentOptions.None);

   ///<summary>A participant in a transaction that votes to roll it back with <see cref="_failure"/> when the transaction prepares to commit.</summary>
   sealed class ParticipantThatFailsOnPrepare(Exception failure) : IEnlistmentNotification
   {
      readonly Exception _failure = failure;

      public void Prepare(PreparingEnlistment preparingEnlistment) => preparingEnlistment.ForceRollback(_failure);
      public void Commit(Enlistment enlistment) => enlistment.Done();
      public void Rollback(Enlistment enlistment) => enlistment.Done();
      public void InDoubt(Enlistment enlistment) => enlistment.Done();
   }
}
