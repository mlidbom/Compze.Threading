using Compze.Threading.Tasks;

namespace Compze.Threading.Tests.Infrastructure.Threading;

///<summary>A lock taken and held on a thread of its own until this is disposed. A mutex's lock belongs to the thread that took it, so whether the<br/>
/// specification's thread can take another mutex meanwhile shows whether the two are one lock.</summary>
public sealed class LockHeldOnAnotherThread : IDisposable
{
   static readonly TimeSpan AcquisitionTimeout = TimeSpan.FromSeconds(30);

   readonly ManualResetEventSlim _release = new();
   readonly Task _holder;

   ///<summary>Waits until the dedicated thread has taken the lock through <paramref name="takeLock"/>.</summary>
   public LockHeldOnAnotherThread(Func<IDisposable> takeLock)
   {
      using var held = new ManualResetEventSlim();
      _holder = Task.RunOnDedicatedThreadAsync(() =>
      {
         using(takeLock())
         {
            held.Set();
            _release.Wait();
         }
      });
#pragma warning disable VSTHRD002 // The lock is thread-affine: this thread waits for another thread to hold it, synchronously as the specification runs.
      if(WaitHandle.WaitAny([held.WaitHandle, ((IAsyncResult)_holder).AsyncWaitHandle], AcquisitionTimeout) == WaitHandle.WaitTimeout)
         throw new TimeoutException($"The other thread didn't take the lock within {AcquisitionTimeout}.");
      if(_holder.IsCompleted) _holder.GetAwaiter().GetResult(); //It ended without holding the lock: this throws what ended it.
#pragma warning restore VSTHRD002
   }

   ///<summary>Waits for the holder to release its lock and finish.</summary>
   public void Dispose()
   {
      _release.Set();
#pragma warning disable VSTHRD002 // The holder, released, disposes the lock and ends; this waits for that, synchronously as the specification runs.
      _holder.GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
      _release.Dispose();
   }
}
