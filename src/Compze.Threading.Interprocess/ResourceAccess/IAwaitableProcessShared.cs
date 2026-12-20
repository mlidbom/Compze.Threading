using Compze.Threading.ResourceAccess;

using Compze.Threading.ResourceAccess._internal;
namespace Compze.Threading.Interprocess.ResourceAccess;

///<summary>Factory for creating <see cref="IAwaitableProcessShared{TShared}"/> instances that protect a shared object with a cross-process <see cref="IAwaitableMutex"/>.
///<para><b>NOTE:</b> The shared object is NOT shared across processes — each process holds its own instance in its own memory space.
/// The mutex coordinates <em>timing</em> so only one process enters the critical section at a time.
/// This is useful for protecting access to an external resource (file, port, database) rather than for sharing data between processes.
/// For genuine cross-process shared state, use <see cref="IInterprocessObject{T}"/> instead.</para>
///</summary>
public interface IAwaitableProcessShared
{
#pragma warning disable CA2000 // Mutex ownership transfers to AwaitableProcessShared which disposes it
   ///<summary>Returns a new <see cref="IAwaitableProcessShared{TShared}"/> whose <see cref="IAwaitableProcessShared{TShared}.Mutex"/> is the<br/>
   /// <see cref="IAwaitableMutex"/> whose identity is <paramref name="file"/>: see <see cref="IAwaitableMutex.NewGlobal(FileInfo, LockTimeout?, WaitTimeout?, Action)"/>.</summary>
   ///<remarks>The mutex keeps its signal in <paramref name="file"/> for good: nothing deletes it. So the files a program makes these over must be<br/>
   /// a fixed set, never named after what comes and goes, such as the ids of jobs, or they pile up.</remarks>
   public static IAwaitableProcessShared<TShared> NewGlobal<TShared>(FileInfo file, TShared shared, LockTimeout? lockTimeout = null, WaitTimeout? waitTimeout = null, Action? onAbandonedMutex = null)
      where TShared : class =>
      NewGlobal(file, shared, TimeProvider.System, lockTimeout, waitTimeout, onAbandonedMutex);

   ///<summary>Protects <paramref name="shared"/> with the mutex of <paramref name="file"/>. This instance's condition waits use<br/>
   /// <paramref name="clock"/>. Taking and restoring locks and detecting abandonment use real time.</summary>
   [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)] // A positional null or default still selects the original lock timeout overload.
   public static IAwaitableProcessShared<TShared> NewGlobal<TShared>(FileInfo file, TShared shared, TimeProvider clock, LockTimeout? lockTimeout = null, WaitTimeout? waitTimeout = null, Action? onAbandonedMutex = null)
      where TShared : class =>
      new AwaitableProcessShared<TShared>(shared, IAwaitableMutex.NewGlobal(file, clock, lockTimeout, waitTimeout, onAbandonedMutex));
#pragma warning restore CA2000

   internal class AwaitableProcessShared<TShared>(TShared shared, IAwaitableMutex mutex) : AwaitableShared<TShared>(shared, mutex), IAwaitableProcessShared<TShared>
      where TShared : class
   {
      public IAwaitableMutex Mutex { get; } = mutex;
      public void Dispose() => Mutex.Dispose();
   }
}

///<summary>An <see cref="IAwaitableShared{TShared}"/> backed by a cross-process <see cref="IAwaitableMutex"/>.</summary>
public interface IAwaitableProcessShared<out TShared> : IAwaitableShared<TShared>, IDisposable where TShared : class
{
   ///<summary>The <see cref="IAwaitableMutex"/> used to protect access.</summary>
   IAwaitableMutex Mutex { get; }
}
