using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.TaskRunCE_.RunOnThreadPoolAsync;

///<summary><see cref="TaskRunCE"/>'s <c>Task.RunOnThreadPoolAsync(Func&lt;Task&gt;)</c>.</summary>
public class For_async_work
{
   static readonly InvalidOperationException TheFailure = new();

   [XF] public async Task starts_it_on_a_thread_pool_thread()
   {
      var startedOnAThreadPoolThread = false;
      await Task.RunOnThreadPoolAsync(async () =>
      {
         startedOnAThreadPoolThread = Thread.CurrentThread.IsThreadPoolThread;
         await Task.Yield();
      });
      startedOnAThreadPoolThread.Must().BeTrue();
   }

   [XF] public async Task its_task_completes_as_the_whole_async_work_does_not_as_its_first_await_is_reached()
   {
      var release = new TaskCompletionSource();
      var finished = false;
      var running = Task.RunOnThreadPoolAsync(async () =>
      {
         await release.Task;
         finished = true;
      });

      (await running.TryWaitAsync(WaitTimeout.Milliseconds(50))).Must().BeFalse();
      release.SetResult();
      await running;
      finished.Must().BeTrue();
   }

   [XF] public async Task its_task_fails_with_the_exception_the_async_work_throws_after_its_first_await() =>
      (await InvokingAsync(() => Task.RunOnThreadPoolAsync(async () =>
      {
         await Task.Yield();
         throw TheFailure;
      })).Must().ThrowAsync<InvalidOperationException>()).Which.Must().Be(TheFailure);

   [XF] public async Task its_task_fails_with_every_exception_of_the_async_work()
   {
      var running = Task.RunOnThreadPoolAsync(() => Task.WhenAll(Task.FromException(new InvalidOperationException()), Task.FromException(new ArgumentException())));
      await Task.WhenAny(running);
      running.Exception!.InnerExceptions.Select(it => it.GetType().Name).Must().SequenceEqual([nameof(InvalidOperationException), nameof(ArgumentException)]);
   }

   [XF] public async Task its_task_is_canceled_when_the_async_work_is_canceled()
   {
      var running = Task.RunOnThreadPoolAsync(() => Task.FromCanceled(new CancellationToken(canceled: true)));
      await Task.WhenAny(running);
      running.Status.Must().Be(TaskStatus.Canceled);
   }
}
