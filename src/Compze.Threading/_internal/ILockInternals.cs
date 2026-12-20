using Compze.Threading.Exceptions;

namespace Compze.Threading._internal;

interface ILockInternals
{
   ///<summary>How long <see cref="LockTimeoutException.Message"/> waits for the holder to release the lock.</summary>
   void SetStackTraceFetchTimeout(WaitTimeout timeout);
}
