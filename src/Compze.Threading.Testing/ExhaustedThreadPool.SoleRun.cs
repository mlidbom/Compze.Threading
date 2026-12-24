using Compze.Internals.Contracts;

namespace Compze.Threading.Testing;

public static partial class ExhaustedThreadPool
{
   ///<summary>The one run in progress in the process, from when this is created until it is disposed. Two would break each other: as the<br/>
   /// first released the pool, the second's call could get a thread-pool thread, and prove nothing.</summary>
   ///<remarks>It lasts until the run has ended, not only until the pool is released: a late call must get the thread-pool thread it may<br/>
   /// have waited for, which another run would occupy.</remarks>
   sealed class SoleRun : IDisposable
   {
      static int _inProgress;

      internal SoleRun() => State.Assert(Interlocked.Exchange(ref _inProgress, 1) == 0,
                                         $"""
                                          Another run of {nameof(ExhaustedThreadPool)} is in progress in this process, and there can be only one at a time, since each exhausts the thread pool of the whole process.
                                          Tests that use it must not run in parallel with any other test: in xUnit, put them in a collection whose CollectionDefinition sets DisableParallelization to true.
                                          Neither the call that it runs nor the diagnosis of a late call can start another run.
                                          """);

      public void Dispose() => Interlocked.Exchange(ref _inProgress, 0);
   }
}
