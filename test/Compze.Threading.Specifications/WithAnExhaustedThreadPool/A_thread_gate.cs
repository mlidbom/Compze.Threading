using Compze.Threading.Tasks;
using System.Transactions;
using Compze.Internals.Contracts;
using Compze.Must;
using Compze.Threading.Tests.Infrastructure.Diagnostics;
using Compze.Threading.Specifications.TestInfrastructure;
using Compze.Threading.Tests.Infrastructure.SystemBX.ThreadingBX.TasksBX;
using Compze.Threading.Tests.Infrastructure.SystemBX.TransactionsBX;
using Compze.Threading.Testing;
using Compze.xUnitBDD;
using static Compze.Internals.Contracts.Contract;
using static Compze.Must.MustActions;
using Xunit;

namespace Compze.Threading.Specifications.WithAnExhaustedThreadPool;

[Collection(nameof(NonParallelCollection))]
public class A_thread_gate
{
   readonly IThreadGate _gate = IThreadGate.NewClosed(WaitTimeout.Seconds(15));

   [XF] public void Open_admits_a_waiting_visitor() => WithAQueuedVisitor(() => _gate.Open().AwaitPassedThroughCountEqualTo(1));

   [XF] public void Close_stops_admitting_visitors() => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() => _gate.Open().Close().IsOpen).Must().BeFalse();

   [XF] public void AwaitPassThrough_returns_after_another_thread_opens_the_gate() => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
   {
      var opener = Task.RunOnDedicatedThreadAsync(() => { _gate.AwaitQueueLengthEqualTo(1); _gate.Open(); });
      try { _gate.AwaitPassThrough(); }
      finally { opener.WaitUnwrappingException(); }
      return _gate.Passed;
   }).Must().Be(1);

   [XF] public void cancelling_AwaitPassThrough_removes_the_queued_visitor() => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
   {
      using var cancellation = new CancellationTokenSource();
      var canceller = Task.RunOnDedicatedThreadAsync(() => { _gate.AwaitQueueLengthEqualTo(1); cancellation.Cancel(); });
      try { Invoking(() => _gate.AwaitPassThrough(cancellation.Token)).Must().Throw<OperationCanceledException>(); }
      finally { canceller.WaitUnwrappingException(); }
      return _gate.Queued;
   }).Must().Be(0);

   [XF] public void AwaitLetOneThreadPassThrough_admits_one_queued_visitor() =>
      WithAQueuedVisitor(() =>
      {
         _gate.AwaitLetOneThreadPassThrough();
         _gate.Passed.Must().Be(1);
      });

   [XF] public void ExecuteWithExclusiveLockWhen_reads_the_number_of_waiting_visitors() =>
      WithAQueuedVisitor(() => _gate.ExecuteWithExclusiveLockWhen(it => it.Queued == 1, () => _gate.Queued).Must().Be(1));

   [XF] public void Await_returns_after_another_thread_opens_the_gate() => AfterTheGateIsOpened(condition => _gate.Await(condition));
   [XF] public void TryAwait_returns_after_another_thread_opens_the_gate() => AfterTheGateIsOpened(condition => _gate.TryAwait(condition).Must().BeTrue());

   [XF] public void AwaitClosed_returns_after_another_thread_closes_the_gate() => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
   {
      _gate.Open();
      return ABlockedCaller.CompletesAfter(() => _gate.AwaitClosed().IsOpen, () => _gate.Close());
   }).Must().BeFalse();

   [XF] public void AwaitQueueLengthEqualTo_observes_a_queued_visitor() => WhenAVisitorArrives(() => _gate.AwaitQueueLengthEqualTo(1));
   [XF] public void TryAwaitQueueLengthEqualTo_observes_a_queued_visitor() => WhenAVisitorArrives(() => _gate.TryAwaitQueueLengthEqualTo(1).Must().BeTrue());
   [XF] public void AwaitPassedThroughCountEqualTo_observes_a_visitor_passing() => WhenAVisitorArrives(() => _gate.AwaitPassedThroughCountEqualTo(1), open: true);
   [XF] public void TryAwaitPassedThroughCountEqualTo_observes_a_visitor_passing() => WhenAVisitorArrives(() => _gate.TryAwaitPassedThroughCountEqualTo(1).Must().BeTrue(), open: true);

   [XF] public void SetPostPassThroughAction_runs_the_action_as_the_visitor_passes() => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
   {
      var called = false;
      _gate.SetPostPassThroughAction(_ => called = true).Open().AwaitPassThrough();
      return called;
   }).Must().BeTrue();

   [XF] public void ThrowPostPassThrough_throws_the_requested_exception_as_the_visitor_passes() => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
   {
      _gate.ThrowPostPassThrough(new InvalidOperationException("visitor")).Open();
      Invoking(() => _gate.AwaitPassThrough()).Must().Throw<InvalidOperationException>().Which.Message.Must().Be("visitor");
   });

   [XF] public void A_post_pass_through_action_can_fail_the_visitors_transaction_on_prepare() => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
   {
      _gate.SetPostPassThroughAction(_ =>
      {
         State.NotNull(Transaction.Current);
         Transaction.Current.FailOnPrepare(new InvalidOperationException("prepare"));
      }).Open();
      Invoking(() =>
      {
         using var transaction = new TransactionScope();
         _gate.AwaitPassThrough();
         transaction.Complete();
      }).Must().Throw<TransactionAbortedException>();
   });

   void WhenAVisitorArrives(Action wait, bool open = false) => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
   {
      if(open) _gate.Open();
      Task? visitor = null;
      try
      {
         ABlockedCaller.CompletesAfter(() => { wait(); return _gate.Requested; },
                                      () => visitor = Task.RunOnDedicatedThreadAsync(() => { _gate.AwaitPassThrough(); })).Must().Be(1);
      }
      finally
      {
         _gate.Open();
         visitor?.WaitUnwrappingException();
      }
   });

   void AfterTheGateIsOpened(Action<Func<IThreadGate, bool>> wait) => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
   {
      var evaluated = IThreadGate.NewOpen(WaitTimeout.Seconds(15));
      var opener = Task.RunOnDedicatedThreadAsync(() =>
      {
         evaluated.Await(it => it.Passed > 0);
         _gate.Open();
      });

      try { wait(Condition); }
      finally { opener.WaitUnwrappingException(); }

      bool Condition(IThreadGate gate)
      {
         evaluated.AwaitPassThrough();
         return gate.IsOpen;
      }
   });

   void WithAQueuedVisitor(Action operation) => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
   {
      var visitor = Task.RunOnDedicatedThreadAsync(() => { _gate.AwaitPassThrough(); });
      try
      {
         _gate.AwaitQueueLengthEqualTo(1);
         operation();
      }
      finally
      {
         _gate.Open();
         visitor.WaitUnwrappingException();
      }
      _gate.Passed.Must().Be(1);
   });
}
