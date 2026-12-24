namespace Compze.Threading.Testing.Specifications.WithAnExhaustedThreadPool;

///<summary>A work item queued to the thread pool when this is created. It runs at once, unless the pool is exhausted.</summary>
sealed class QueuedWorkItem
{
   readonly IThreadGate _run = IThreadGate.NewOpen(WaitTimeout.Seconds(10));

   internal QueuedWorkItem() => ThreadPool.UnsafeQueueUserWorkItem(_ => _run.AwaitPassThrough(), null);

   ///<summary>Whether it runs within a tenth of a second, far longer than a thread pool with a free thread takes to run it.</summary>
   internal bool RunsAtOnce() => _run.TryAwaitPassedThroughCountEqualTo(1, WaitTimeout.Milliseconds(100));

   ///<summary>Waits for it to run: what a call that needs a thread-pool thread does.</summary>
   internal void AwaitRun() => _run.AwaitPassedThroughCountEqualTo(1);
}
