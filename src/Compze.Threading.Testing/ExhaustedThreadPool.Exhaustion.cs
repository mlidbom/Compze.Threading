using Compze.Internals.Contracts;

namespace Compze.Threading.Testing;

public static partial class ExhaustedThreadPool
{
   ///<summary>The exhausted state of the thread pool, from when this is created until it is disposed: the pool's maximum number of worker<br/>
   /// threads is lowered to the number it has, so that it adds none, and a work item that waits for the disposal occupies each of them.</summary>
   sealed class Exhaustion : IDisposable
   {
      static readonly WaitTimeout OccupationTimeout = WaitTimeout.Seconds(30);

      readonly IAwaitableMonitor _monitor = IAwaitableMonitor.New();
      readonly OriginalLimits _originalLimits = new();
      int _occupiedThreads;
      bool _released;

      internal Exhaustion()
      {
         try
         {
            OccupyWorkerThreads(_originalLimits.PinWorkerThreadCount());
         }
         catch
         {
            Dispose();
            throw;
         }
      }

      void OccupyWorkerThreads(int workerThreads)
      {
         //A thread-pool thread that creates this waits here, and then for the call, so it is occupied already.
         var threadsToOccupy = Thread.CurrentThread.IsThreadPoolThread ? workerThreads - 1 : workerThreads;
         for(var index = 0; index < threadsToOccupy; index++) ThreadPool.UnsafeQueueUserWorkItem(_ => OccupyThisThread(), null);

         State.Assert(_monitor.TryAwait(() => _occupiedThreads == threadsToOccupy, waitTimeout: OccupationTimeout),
                      $"The thread pool couldn't be exhausted: only {_monitor.Read(() => _occupiedThreads)} of {threadsToOccupy} worker threads could be occupied within {OccupationTimeout}. Something else keeps the others busy, such as a test that runs in parallel. {ThreadPool.DescribeState()}");
      }

      void OccupyThisThread()
      {
         _monitor.Update(() => { _occupiedThreads++; });
         _monitor.Await(() => _released, waitTimeout: WaitTimeout.Infinite);
      }

      ///<summary>Releases the occupied threads, and gives the pool back the limits it had.</summary>
      public void Dispose()
      {
         _monitor.Update(() => { _released = true; });
         _originalLimits.Restore();
      }

      ///<summary>The limits that the thread pool had when this was created.</summary>
      sealed class OriginalLimits
      {
         readonly int _minimumWorkerThreads;
         readonly int _minimumIoThreads;
         readonly int _maximumWorkerThreads;
         readonly int _maximumIoThreads;

         internal OriginalLimits()
         {
            ThreadPool.GetMinThreads(out _minimumWorkerThreads, out _minimumIoThreads);
            ThreadPool.GetMaxThreads(out _maximumWorkerThreads, out _maximumIoThreads);
         }

         ///<summary>Makes the pool keep the worker threads it has, or the fewest it accepts as its maximum, neither more nor fewer, and<br/>
         /// returns how many that is.</summary>
         internal int PinWorkerThreadCount()
         {
            var workerThreads = Math.Max(Math.Max(Environment.ProcessorCount, _minimumWorkerThreads), ThreadPool.ThreadCount);
            State.Assert(ThreadPool.SetMaxThreads(workerThreads, _maximumIoThreads), $"The thread pool refused {workerThreads} as its maximum number of worker threads. {ThreadPool.DescribeState()}")
                 .Assert(ThreadPool.SetMinThreads(workerThreads, _minimumIoThreads), $"The thread pool refused {workerThreads} as its minimum number of worker threads. {ThreadPool.DescribeState()}");
            return workerThreads;
         }

         internal void Restore()
         {
            ThreadPool.SetMinThreads(_minimumWorkerThreads, _minimumIoThreads);
            ThreadPool.SetMaxThreads(_maximumWorkerThreads, _maximumIoThreads);
         }
      }
   }
}
