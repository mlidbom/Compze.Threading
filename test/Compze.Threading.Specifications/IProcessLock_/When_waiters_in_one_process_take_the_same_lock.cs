using Compze.Must;
using Compze.Threading.Interprocess;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.IProcessLock_;

public class When_waiters_in_one_process_take_the_same_lock : ProcessLockSpecification
{
   [XF(Skip = "Ordered waits are supported on Windows and Linux.", SkipType = typeof(When_processes_wait_for_the_same_lock), SkipUnless = nameof(When_processes_wait_for_the_same_lock.HasOrderedWaits))]
   public async Task a_newcomer_cannot_pass_either_waiter_even_when_the_one_between_them_cancels()
   {
      Task<IProcessLockHold> first;
      Task<IProcessLockHold> second;
      using(await Lock.TakeAsync(Purpose, WaitTimeout.Zero))
      {
         using var cancellation = new CancellationTokenSource();
         first = Lock.TakeAsync("first", Patience);
         var cancelled = Lock.TryTakeAsync("cancelled", Patience, cancellation.Token);
         second = AnotherInstanceOfTheLock().TakeAsync("second", Patience);
         await cancellation.CancelAsync();
         await InvokingAsync(async () => Holding(await cancelled)).Must().ThrowAsync<OperationCanceledException>();
      }

      using(var newcomer = await Lock.TryTakeAsync(Purpose, WaitTimeout.Zero)) newcomer.Must().BeNull();
      var earlier = await Task.WhenAny(first, second);
      using(await earlier) (earlier == first).Must().BeTrue();
      using var secondHold = await second;
   }
}
