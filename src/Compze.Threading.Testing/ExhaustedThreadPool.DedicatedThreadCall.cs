using System.Diagnostics;
using Compze.Internals.Contracts;

namespace Compze.Threading.Testing;

public static partial class ExhaustedThreadPool
{
   ///<summary>A call that runs on a thread of its own, started when this is created.</summary>
   sealed class DedicatedThreadCall<TResult>
   {
      readonly IAwaitableMonitor _monitor = IAwaitableMonitor.New();
      readonly Stopwatch _stopwatch = Stopwatch.StartNew();
      Outcome<TResult>? _outcome;

      internal DedicatedThreadCall(Func<TResult> call)
      {
         Thread = new Thread(() => Finish(Outcome<TResult>.Of(call))) { IsBackground = true, Name = $"{nameof(ExhaustedThreadPool)} call" };
         Thread.Start();
      }

      internal Thread Thread { get; }

      void Finish(Outcome<TResult> outcome) => _monitor.Update(() =>
      {
         _stopwatch.Stop();
         _outcome = outcome;
      });

      internal bool TryAwaitFinish(WaitTimeout timeout) => _monitor.TryAwait(() => _outcome is not null, waitTimeout: timeout);

      ///<summary>What the call that has finished returned or threw.</summary>
      internal Outcome<TResult> Outcome => _monitor.Read(() => _outcome._assert().NotNull());

      ///<summary>How long the call that has finished took.</summary>
      internal TimeSpan Duration => _monitor.Read(() => _stopwatch.Elapsed);
   }
}
