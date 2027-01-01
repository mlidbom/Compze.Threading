using System.Transactions;

namespace Compze.Threading.Testing;

///<summary>A snapshot of a <see cref="Transaction"/>'s state at a point in time.</summary>
public class TransactionSnapshot(Transaction transaction)
{
   ///<summary>The <see cref="System.Transactions.IsolationLevel"/> of the transaction at the time the snapshot was taken.</summary>
   public IsolationLevel IsolationLevel { get; } = transaction.IsolationLevel;

   ///<summary>Null when the thread has no transaction that it can use: no ambient one, one whose <see cref="TransactionScope"/> has completed, or a disposed one.</summary>
   internal static TransactionSnapshot? TakeSnapshot() => GetAmbientTransaction() is {} ambientTransaction ? TakeSnapshotUnlessDisposed(ambientTransaction) : null;

   static Transaction? GetAmbientTransaction()
   {
      try { return Transaction.Current; }
      catch(InvalidOperationException) { return null; } //The ambient TransactionScope has completed. No public API of .NET tells whether it has.
   }

   static TransactionSnapshot? TakeSnapshotUnlessDisposed(Transaction transaction)
   {
      try { return new TransactionSnapshot(transaction); }
      catch(ObjectDisposedException) { return null; } //Happens in background work when the TransactionScope it inherited disposes the transaction after GetAmbientTransaction has returned it.
   }
}
