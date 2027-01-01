using System.Transactions;

namespace Compze.Threading.Testing;

///<summary>A snapshot of a <see cref="Transaction"/>'s state at a point in time.</summary>
public class TransactionSnapshot(Transaction transaction)
{
   ///<summary>The <see cref="System.Transactions.IsolationLevel"/> of the transaction at the time the snapshot was taken.</summary>
   public IsolationLevel IsolationLevel { get; } = transaction.IsolationLevel;

   internal static TransactionSnapshot? TakeSnapshot() => GetUsableAmbientTransaction() is {} transaction ? new TransactionSnapshot(transaction) : null;

   ///<summary>Null without an ambient transaction, and in a <see cref="TransactionScope"/> that has completed, where .NET lets nobody use the transaction.</summary>
   static Transaction? GetUsableAmbientTransaction()
   {
      try { return Transaction.Current; }
      catch(InvalidOperationException) { return null; } //The ambient TransactionScope has completed. No public API of .NET tells whether it has.
   }
}
