using System.Collections.Concurrent;
using System.Diagnostics;
using Compze.Threading.Tests.Infrastructure.SystemBX;
using Compze.Threading.Tests.Infrastructure.SystemBX.ThreadingBX;
using JetBrains.Annotations;

namespace Compze.Threading.Tests.Infrastructure.Performance;

//ncrunch: no coverage start

///<summary>Extensions to the Stopwatch class and related functionality.</summary>
public static class StopwatchBX
{
   ///<summary>Measures how long it takes to execute <paramref name="action"/></summary>
   internal static TimeSpan TimeExecution([InstantHandle] Action action) => new Stopwatch().TimeExecution(action);

   ///<summary>Measures how long it takes to execute <paramref name="action"/></summary>
   static TimeSpan TimeExecution(this Stopwatch @this, [InstantHandle] Action action)
   {
      @this.Reset();
      @this.Start();
      action();
      return @this.Elapsed;
   }

   // ReSharper disable once MethodOverloadWithOptionalParameter
   internal static TimedExecutionSummary TimeExecution([InstantHandle] Action action, int iterations = 1)
   {
      var total = TimeExecution(
         () =>
         {
            for(var i = 0; i < iterations; i++)
            {
               action();
            }
         });

      return new TimedExecutionSummary(iterations, total);
   }

   internal static TimedThreadedExecutionSummary TimeExecutionThreaded([InstantHandle] Action action, int iterations = 1, int maxDegreeOfParallelism = -1)
   {
      maxDegreeOfParallelism = maxDegreeOfParallelism == -1
                                  ? Math.Max(Environment.ProcessorCount / 2, 4)
                                  : maxDegreeOfParallelism;

      maxDegreeOfParallelism = Math.Min(maxDegreeOfParallelism, iterations);

      var individual = new ConcurrentStack<TimeSpan>();

      //Profiling shows that the max time for this line to execute is quite high. So it should be improving consistency of measurements significantly as compared to taking the hit during timing.
      ThreadPool.TryToEnsureSufficientIdleThreadsToRunTasksConcurrently(maxDegreeOfParallelism);

      var total = TimeExecution(
         () => Parallel.For(fromInclusive: 0,
                            toExclusive: iterations,
                            body: _ =>
                            {
                               var timing = TimedAction();
                               individual.Push(timing);
                            },
                            parallelOptions: new ParallelOptions { MaxDegreeOfParallelism = maxDegreeOfParallelism }));

      return new TimedThreadedExecutionSummary(iterations, individual.ToList(), total);

      TimeSpan TimedAction() => TimeExecution(action);
   }

   public class TimedExecutionSummary(int iterations, TimeSpan total)
   {
      int Iterations { get; } = iterations;
      public TimeSpan Total { get; } = total;
      internal TimeSpan Average => (Total.TotalMilliseconds / Iterations).Milliseconds();
   }

   public class TimedThreadedExecutionSummary(int iterations, IReadOnlyList<TimeSpan> individualExecutionTimes, TimeSpan total, string description = "")
      : TimedExecutionSummary(iterations, total)
   {
      readonly string _description = description;

      public IReadOnlyList<TimeSpan> IndividualExecutionTimes { get; } = individualExecutionTimes;

      public override string ToString() => $"""

                                            {_description}
                                            Total: {Total.FormatReadable()}
                                            Average: {Average.FormatReadable()}

                                            Individual execution times
                                                Average: {IndividualExecutionTimes.Average().FormatReadable()}
                                                Min:     {IndividualExecutionTimes.Min().FormatReadable()}
                                                Max:     {IndividualExecutionTimes.Max().FormatReadable()}
                                                Sum:     {IndividualExecutionTimes.Sum().FormatReadable()}

                                            """;
   }
}
