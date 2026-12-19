using Compze.Threading.Tasks;

namespace Compze.Threading.Tests.Infrastructure.SystemBX.ThreadingBX;

///<summary>What the specification harness adds to the .NET <see cref="ThreadPool"/>.</summary>
static class ThreadPoolBX
{
   extension(ThreadPool)
   {
      ///<summary>Holds <paramref name="concurrentTaskCount"/> thread-pool threads at once, until the pool has added as many, so that that<br/>
      /// many tasks can then run concurrently without waiting for the pool to add threads.</summary>
      internal static void TryToEnsureSufficientIdleThreadsToRunTasksConcurrently(int concurrentTaskCount)
      {
         using var waitForAllThreadsToStart = new CountdownEvent(concurrentTaskCount);
#pragma warning disable VSTHRD002 // Holding thread-pool threads until the pool has added enough of them is what this does.
         Task.WaitAll(Enumerable.Range(1, concurrentTaskCount).Select(_ => Task.RunOnThreadPoolAsync(() =>
         {
            // ReSharper disable AccessToDisposedClosure
            waitForAllThreadsToStart.Signal(1);
            waitForAllThreadsToStart.Wait();
         })).ToArray());
#pragma warning restore VSTHRD002
      }
   }
}
