namespace Compze.Threading;

public partial interface IAwaitableMonitor
{
   partial class AwaitableMonitor
   {
      ///<summary>The <see cref="IUpdateLock"/> a <see cref="AwaitableMonitor"/> hands out: disposing it wakes the threads waiting for a condition, so they reevaluate it, and releases the lock.<br/>
      /// The monitor reuses it until a nested condition wait suspends its caller’s scopes.</summary>
      sealed class UpdateLock(IUpdateLockOwner owner) : IUpdateLock
      {
         IUpdateLockOwner _owner = owner;

         internal void LostOwnership(AwaitableMonitor monitor) => _owner = new LostUpdateLockOwner(monitor);

         public void Dispose() => _owner.ReleaseUpdateLock();
      }

      internal interface IUpdateLockOwner { void ReleaseUpdateLock(); }

      ///<summary>Disposing a lost update scope still publishes the caller's changes. It has no lock left to release.</summary>
      sealed class LostUpdateLockOwner(AwaitableMonitor monitor) : IUpdateLockOwner
      {
         readonly AwaitableMonitor _monitor = monitor;
         public void ReleaseUpdateLock() => _monitor.NotifyWaitersAboutUpdate();
      }
   }
}
