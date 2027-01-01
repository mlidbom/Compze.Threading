namespace Compze.Threading.Testing;

///<summary>A snapshot of a thread's state, taken when the thread arrives at an <see cref="IThreadGate"/>, before it waits for the gate to open.</summary>
public class ThreadSnapshot
{
   ///<summary>The <see cref="TransactionSnapshot"/> of the thread's ambient transaction when the thread arrived at the gate. Null if:<br/>
   /// - there was no ambient transaction<br/>
   /// - the ambient <see cref="System.Transactions.TransactionScope"/> had completed, even if its transaction was still active<br/>
   /// - the transaction was disposed<br/>
   /// A transaction that had been rolled back or committed, but not disposed, has a snapshot.</summary>
   public TransactionSnapshot? Transaction { get; } = TransactionSnapshot.TakeSnapshot();
}
