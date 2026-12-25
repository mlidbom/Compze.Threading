using Compze.Threading.Exceptions;

namespace Compze.Threading;

public partial interface IAwaitableMonitor
{
   partial class AwaitableMonitor
   {
      ///<summary>The outer scopes a synchronous condition wait released. Other threads use their own scopes while these<br/>
      /// are suspended, so a failed restoration can invalidate exactly the scopes the caller lost.</summary>
      readonly record struct SuspendedCallerLocks(ReadLock ReadLock, UpdateLock UpdateLock, int Levels)
      {
         //refactor: This is a record struct, which our C# rule "No records" forbids. Make it an ordinary readonly struct: nothing compares its values.
         internal void Restore(AwaitableMonitor monitor, LockTimeout timeout, bool interrupted, CancellationToken waitCancellation)
         {
            try
            {
               if(!monitor._monitor.TryTakeLock(timeout, CancellationToken.None))
                  throw monitor.RegisterTimeoutException(timeout, LockTimeoutException.WhileRestoringCallerLocks(interrupted || waitCancellation.IsCancellationRequested));
            }
            catch
            {
               ReadLock.Invalidate();
               UpdateLock.LostOwnership(monitor);
               throw;
            }

            monitor._monitor.Reenter(Levels - 1);
            monitor._readLock = ReadLock;
            monitor._updateLock = UpdateLock;
         }
      }
   }
}
