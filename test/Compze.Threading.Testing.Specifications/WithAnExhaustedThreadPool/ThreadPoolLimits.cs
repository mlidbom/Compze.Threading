namespace Compze.Threading.Testing.Specifications.WithAnExhaustedThreadPool;

///<summary>Limits of the thread pool's number of worker threads.</summary>
sealed class ThreadPoolLimits(int minimum, int maximum)
{
   internal int Minimum { get; } = minimum;
   internal int Maximum { get; } = maximum;

   ///<summary>The thread pool's limits now.</summary>
   internal static ThreadPoolLimits Current
   {
      get
      {
         ThreadPool.GetMinThreads(out var minimum, out _);
         ThreadPool.GetMaxThreads(out var maximum, out _);
         return new ThreadPoolLimits(minimum, maximum);
      }
   }

   ///<summary>Runs <paramref name="action"/> while the thread pool has these limits.</summary>
   internal void ApplyDuring(Action action)
   {
      var original = Current;
      Apply();
      try { action(); }
      finally { original.Apply(); }
   }

   void Apply()
   {
      ThreadPool.GetMinThreads(out _, out var minimumIoThreads);
      ThreadPool.GetMaxThreads(out _, out var maximumIoThreads);
      ThreadPool.SetMinThreads(1, minimumIoThreads); //The pool refuses a maximum below its minimum.
      ThreadPool.SetMaxThreads(Maximum, maximumIoThreads);
      ThreadPool.SetMinThreads(Minimum, minimumIoThreads);
   }
}
