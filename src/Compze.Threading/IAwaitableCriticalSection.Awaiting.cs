using Compze.Threading.Exceptions;
using Compze.Threading.Tasks;

namespace Compze.Threading;

public partial interface IAwaitableCriticalSection
{
#pragma warning disable CA1068 // Passing cancellation token around is standard practice in modern .NET while the timeout overrides are very rarely used. We don't want to force the common case to use named parameters.
   ///<summary>Blocks until <paramref name="condition"/> returns true. Throws <see cref="AwaitingConditionTimeoutException"/> if <paramref name="waitTimeout"/> expires.<br/>
   /// The read lock is released before returning. Use <see cref="ReadWhen{TReturn}"/> to read the state that satisfied <paramref name="condition"/> under the same lock.</summary>
   Unit Await(Func<bool> condition, CancellationToken cancellationToken = default, WaitTimeout? waitTimeout = null, LockTimeout? lockTimeout = null)
   {
      if(!TryAwait(condition, cancellationToken, waitTimeout, lockTimeout))
         throw new AwaitingConditionTimeoutException();
      return unit;
   }

   ///<summary>Awaits until <paramref name="condition"/> returns true, holding no thread while it waits.<br/>
   /// Throws <see cref="AwaitingConditionTimeoutException"/> if <paramref name="waitTimeout"/> expires.<br/>
   /// The async counterpart of <see cref="Await"/>. See <see cref="IAwaitableCriticalSection"/> for how async condition waits work.</summary>
   async Task AwaitAsync(Func<bool> condition, CancellationToken cancellationToken = default, WaitTimeout? waitTimeout = null, LockTimeout? lockTimeout = null)
   {
      if(!await TryAwaitAsync(condition, cancellationToken, waitTimeout, lockTimeout).caf())
         throw new AwaitingConditionTimeoutException();
   }

   ///<summary>Blocks until <paramref name="condition"/> returns true or <paramref name="waitTimeout"/> expires. Returns false if the wait times out, else true.</summary>
   bool TryAwait(Func<bool> condition, CancellationToken cancellationToken = default, WaitTimeout? waitTimeout = null, LockTimeout? lockTimeout = null)
   {
      using var readLock = TryTakeReadLockWhen(condition, cancellationToken, waitTimeout, lockTimeout);
      return readLock != null;
   }
#pragma warning restore CA1068
}
