namespace Compze.Threading;

public partial interface IAwaitableMonitor
{
   partial class AwaitableMonitor
   {
      ///<summary>The <see cref="IReadLock"/>, and the <see cref="ILock"/>, a <see cref="AwaitableMonitor"/> hands out: disposing it releases the lock.<br/>
      /// The monitor reuses it until a nested condition wait suspends its caller’s scopes.</summary>
      sealed class ReadLock(AwaitableMonitor monitor) : ILock, IReadLock
      {
         AwaitableMonitor? _monitor = monitor;

         internal void Invalidate() => _monitor = null;

         public void Dispose() => _monitor?.ReleaseLock();
      }
   }
}
