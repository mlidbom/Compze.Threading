using Compze.Threading;
using Compze.Threading.Interprocess;
using JetBrains.Annotations;

namespace Compze.Threading.Tests.Infrastructure.Performance;

///<summary>Asserts that a scenario runs within time limits: its total time, or its average time per iteration, giving it several tries,<br/>
/// since one slow try proves little on a busy machine. The environment variables that <see cref="PerformanceTestEnvironment"/> reads scale the<br/>
/// limits for a slow machine, or drop them, the scenario then running as a stress test only.</summary>
public static partial class TimeAsserter
{
   const int MaxTriesLimit = 40;
   const int MaxTriesDefault = 10;

#pragma warning disable CA1068 // Magnus, topic 70 (2026-12-02): callers pass setup, teardown and retry overrides more rarely than the cancellation token.
   public static StopwatchBX.TimedExecutionSummary Execute([InstantHandle] Action action,
                                                           int iterations = 1,
                                                           TimeSpan? maxAverage = null,
                                                           TimeSpan? maxTotal = null,
                                                           string description = "",
                                                           CancellationToken cancellationToken = default,
                                                           uint maxTries = MaxTriesDefault,
                                                           [InstantHandle] Action? setup = null,
                                                           [InstantHandle] Action? tearDown = null) =>
      RunTheTriesInItsTurn(() => StopwatchBX.TimeExecution(action, iterations), iterations, maxAverage, maxTotal, description, setup, tearDown, maxTries, cancellationToken);

   public static StopwatchBX.TimedThreadedExecutionSummary ExecuteThreaded([InstantHandle] Action action,
                                                                           int iterations = 1,
                                                                           TimeSpan? maxAverage = null,
                                                                           TimeSpan? maxTotal = null,
                                                                           string description = "",
                                                                           CancellationToken cancellationToken = default,
                                                                           [InstantHandle] Action? setup = null,
                                                                           [InstantHandle] Action? tearDown = null,
                                                                           uint maxTries = MaxTriesDefault,
                                                                           int maxDegreeOfParallelism = -1) =>
      RunTheTriesInItsTurn(() => StopwatchBX.TimeExecutionThreaded(action, iterations, maxDegreeOfParallelism), iterations, maxAverage, maxTotal, description, setup, tearDown, maxTries, cancellationToken);
#pragma warning restore CA1068

   ///<summary>Performance tests take turns, across every process on the machine: timings measured beside another performance test would measure<br/>
   /// the two of them. The same lock file as Compze's TimeAsserter, so that this repository's performance tests take turns with Compze's too.</summary>
   static readonly IProcessLock PerformanceTestTurn = IProcessLock.New(new FileInfo(Path.Combine(Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "Compze")).FullName, "Compze.TimeAsserter.PerformanceTestTurn.lock")));

   ///<summary>How long a performance test waits for its turn: others may be queued ahead of it, each trying up to <see cref="MaxTriesLimit"/> times.</summary>
   static readonly WaitTimeout HowLongToWaitForTheTurn = WaitTimeout.Minutes(5);

   static TReturnValue RunTheTriesInItsTurn<TReturnValue>([InstantHandle] Func<TReturnValue> runScenario,
                                                     int iterations,
                                                     TimeSpan? maxAverage,
                                                     TimeSpan? maxTotal,
                                                     string description,
                                                     [InstantHandle] Action? setup,
                                                     [InstantHandle] Action? tearDown,
                                                     uint maxTries, CancellationToken cancellationToken) where TReturnValue : StopwatchBX.TimedExecutionSummary
   {
      using(PerformanceTestTurn.Take(TurnPurpose(description), HowLongToWaitForTheTurn, cancellationToken))
      {
         var assertion = TimeAssertion.Start(iterations, maxAverage, maxTotal, description, maxTries);
         while(true)
         {
            cancellationToken.ThrowIfCancellationRequested();
            setup?.Invoke();
            try
            {
               var executionSummary = runScenario();
               if(assertion.KeptWithinTheLimits(executionSummary)) return executionSummary;
            }
            finally
            {
               tearDown?.Invoke();
            }

            cancellationToken.WaitHandle.WaitOne(assertion.PauseBeforeTheNextTry());
         }
      }
   }

   static string TurnPurpose(string description) => $"the performance test \"{description}\"";
}
