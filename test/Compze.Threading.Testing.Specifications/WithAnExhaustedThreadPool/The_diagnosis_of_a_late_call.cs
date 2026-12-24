using Compze.Must;
using Compze.Threading.Tests.Infrastructure;
using Compze.Threading.Tests.Infrastructure.Diagnostics;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Testing.Specifications.WithAnExhaustedThreadPool;

[Collection(nameof(NonParallelCollection))]
public class The_diagnosis_of_a_late_call
{
   readonly IThreadGate _gate = IThreadGate.NewClosed(WaitTimeout.Seconds(30));

   [XF] public void collects_its_evidence_while_the_pool_is_exhausted_and_describes_it_in_the_failures_message_once_the_pool_is_released()
   {
      FailureDiagnosedBy(_ =>
      {
         var ranWhileCollecting = new QueuedWorkItem().RunsAtOnce();
         return () => $"A work item ran at once while collecting: {ranWhileCollecting}, while describing: {new QueuedWorkItem().RunsAtOnce()}";
      }).Message.Must().Contain("A work item ran at once while collecting: False, while describing: True");
   }

   [XF] public void gets_the_calls_thread()
   {
      Thread? callThread = null;
      Thread? diagnosedThread = null;
      FailureDiagnosedBy(thread =>
      {
         diagnosedThread = thread;
         return () => "";
      }, beforeItIsLate: () => callThread = Thread.CurrentThread);
      diagnosedThread.Must().NotBeNull().ReferenceEqual(callThread);
   }

   [XF] public void that_fails_to_collect_its_evidence_is_described_in_the_failures_message_by_its_exception() =>
      FailureDiagnosedBy(_ => throw new IntentionalSpecificationException()).Message.Must().Contain($"Diagnosing the late call failed: {typeof(IntentionalSpecificationException).FullName}");

   [XF] public void that_fails_to_describe_its_evidence_is_described_in_the_failures_message_by_its_exception() =>
      FailureDiagnosedBy(_ => () => throw new IntentionalSpecificationException()).Message.Must().Contain($"Diagnosing the late call failed: {typeof(IntentionalSpecificationException).FullName}");

   [XF] public void can_read_where_the_calls_thread_waited_from_a_dump_of_the_process() =>
      FailureOfALateCall(call => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(call, LateCallTimeout.Short))
        .Message.Must().Contain($"{nameof(The_diagnosis_of_a_late_call)}.{nameof(WaitAtTheGate)}()");

   TimeoutException FailureDiagnosedBy(Func<Thread, Func<string>> diagnose, Action? beforeItIsLate = null) =>
      FailureOfALateCall(call => ExhaustedThreadPool.Run(() =>
      {
         beforeItIsLate?.Invoke();
         call();
      }, LateCallTimeout.Short, diagnose));

   ///<summary>What <paramref name="run"/> throws when its call waits until the thread pool is released.</summary>
   TimeoutException FailureOfALateCall(Action<Action> run) => Invoking(() => run(WaitAtTheGate)).Must().Throw<TimeoutException>().Which;

   void WaitAtTheGate()
   {
      ThreadPool.UnsafeQueueUserWorkItem(_ => _gate.Open(), null);
      _gate.AwaitPassThrough();
   }
}
