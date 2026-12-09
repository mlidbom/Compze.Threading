using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.TaskWaitCE_;

///<summary><see cref="TaskWaitCE"/>'s TryWaitAsync: a wait of at most a <see cref="WaitTimeout"/> for a task, which returns whether the task finished.</summary>
public class TryWaitAsync
{
   static readonly WaitTimeout Patience = WaitTimeout.Seconds(10);
   static readonly WaitTimeout ATimeoutThatExpires = WaitTimeout.Milliseconds(50);

   public class for_a_task_that_has_already_finished
   {
      [XF] public async Task returns_true_without_waiting()
      {
         var waiting = Task.CompletedTask.TryWaitAsync(WaitTimeout.Zero);
         waiting.IsCompletedSuccessfully.Must().BeTrue();
         (await waiting).Must().BeTrue();
      }

      [XF] public async Task that_failed_returns_true_without_throwing() =>
         (await Task.FromException(new InvalidOperationException()).TryWaitAsync(WaitTimeout.Zero)).Must().BeTrue();

      [XF] public async Task that_was_canceled_returns_true_without_throwing() =>
         (await Task.FromCanceled(new CancellationToken(canceled: true)).TryWaitAsync(WaitTimeout.Zero)).Must().BeTrue();
   }

   public class for_a_task_that_finishes_while_it_waits
   {
      [XF] public async Task returns_true()
      {
         var task = new TaskCompletionSource();
         var waiting = task.Task.TryWaitAsync(Patience);
         task.SetResult();
         (await waiting).Must().BeTrue();
      }
   }

   public class for_a_task_that_does_not_finish_before_the_wait_timeout_expires
   {
      [XF] public async Task returns_false() => (await new TaskCompletionSource().Task.TryWaitAsync(ATimeoutThatExpires)).Must().BeFalse();

      [XF] public async Task with_WaitTimeout_Zero_returns_false_without_waiting()
      {
         var waiting = new TaskCompletionSource().Task.TryWaitAsync(WaitTimeout.Zero);
         waiting.IsCompletedSuccessfully.Must().BeTrue();
         (await waiting).Must().BeFalse();
      }
   }

   public class for_a_task_that_fails_while_it_waits
   {
      readonly TaskCompletionSource _task = new();
      readonly InvalidOperationException _failure = new();

      async Task<bool> WaitingWhileTheTaskFailsAsync()
      {
         var waiting = _task.Task.TryWaitAsync(Patience);
         _task.SetException(_failure);
         return await waiting;
      }

      [XF] public async Task returns_true_without_throwing() => (await WaitingWhileTheTaskFailsAsync()).Must().BeTrue();

      [XF] public async Task awaiting_the_task_afterwards_throws_its_failure()
      {
         await WaitingWhileTheTaskFailsAsync();
         (await InvokingAsync(() => _task.Task).Must().ThrowAsync<InvalidOperationException>()).Which.Must().Be(_failure);
      }
   }

   public class for_a_task_that_is_canceled_while_it_waits
   {
      [XF] public async Task returns_true_without_throwing()
      {
         var task = new TaskCompletionSource();
         var waiting = task.Task.TryWaitAsync(Patience);
         task.SetCanceled();
         (await waiting).Must().BeTrue();
      }
   }

   public class for_a_task_with_a_result
   {
      [XF] public async Task that_finishes_while_it_waits_returns_true_and_the_task_gives_its_result()
      {
         var task = new TaskCompletionSource<int>();
         var waiting = task.Task.TryWaitAsync(Patience);
         task.SetResult(42);
         (await waiting).Must().BeTrue();
         (await task.Task).Must().Be(42);
      }

      [XF] public async Task that_does_not_finish_before_the_wait_timeout_expires_returns_false() =>
         (await new TaskCompletionSource<int>().Task.TryWaitAsync(ATimeoutThatExpires)).Must().BeFalse();

      [XF] public async Task that_fails_while_it_waits_returns_true_without_throwing()
      {
         var task = new TaskCompletionSource<int>();
         var waiting = task.Task.TryWaitAsync(Patience);
         task.SetException(new InvalidOperationException());
         (await waiting).Must().BeTrue();
      }

      [XF] public async Task that_is_canceled_while_it_waits_returns_true_without_throwing()
      {
         var task = new TaskCompletionSource<int>();
         var waiting = task.Task.TryWaitAsync(Patience);
         task.SetCanceled();
         (await waiting).Must().BeTrue();
      }
   }

   public class when_its_cancellation_token_is_canceled
   {
      [XF] public async Task before_the_task_finishes_it_throws_an_OperationCanceledException()
      {
         using var cancellation = new CancellationTokenSource();
         var waiting = new TaskCompletionSource().Task.TryWaitAsync(Patience, cancellation.Token);
         await cancellation.CancelAsync();
         await InvokingAsync(() => waiting).Must().ThrowAsync<OperationCanceledException>();
      }

      [XF] public async Task for_a_task_that_has_already_finished_it_returns_true() =>
         (await Task.CompletedTask.TryWaitAsync(Patience, new CancellationToken(canceled: true))).Must().BeTrue();
   }
}
