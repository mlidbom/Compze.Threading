using Compze.Threading.Tasks;
using Compze.Must;
using Compze.Threading.Tests.Infrastructure.Diagnostics;
using Compze.Threading.Specifications.TestInfrastructure;
using Compze.Threading.Tests.Infrastructure.SystemBX.ThreadingBX.TasksBX;
using Compze.Threading.Specifications.IAwaitableCriticalSection_.Infrastructure;
using Compze.Threading.Testing;
using Xunit;

namespace Compze.Threading.Specifications.WithAnExhaustedThreadPool;

[Collection(nameof(NonParallelCollection))]
public class Cancelling_a_synchronous_condition_wait
{
   [IAwaitableCriticalSectionCancellationMatrix] public void TryAwait_propagates_the_cancellation_from_another_thread()
   {
      using var factory = new IAwaitableCriticalSectionCancellationMatrixAttribute.CancellationFactory();
      var section = factory.Create(LockTimeout.Seconds(15), WaitTimeout.Seconds(15));
      using var trigger = factory.CreateCancellationTrigger();
      var expected = factory.ExpectedExceptionType;

      var failure = ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
      {
         var waitingThread = Thread.CurrentThread;
         var evaluated = IThreadGate.NewOpen(WaitTimeout.Seconds(15));
         var canceller = Task.RunOnDedicatedThreadAsync(() =>
         {
            evaluated.Await(it => it.Passed > 0);
            using(section.TakeReadLock()) {}
            trigger.Cancel(waitingThread);
         });

         try { return Record.Exception(() => section.TryAwait(Condition, trigger.Token)); }
         finally { canceller.WaitUnwrappingException(); }

         bool Condition()
         {
            evaluated.AwaitPassThrough();
            return false;
         }
      });

      (failure?.GetType()).Must().Be(expected);
   }
}
