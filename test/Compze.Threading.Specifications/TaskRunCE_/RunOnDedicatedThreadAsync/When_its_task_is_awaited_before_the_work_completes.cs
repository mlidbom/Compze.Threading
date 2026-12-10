using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;

namespace Compze.Threading.Specifications.TaskRunCE_.RunOnDedicatedThreadAsync;

///<summary>An await of the task that suspends, the work not yet complete, configured by <c>ConfigureAwait(false)</c> alone: had the task<br/>
/// run its continuations synchronously, the code after the await would run on the dedicated thread that completes it.</summary>
public class When_its_task_is_awaited_before_the_work_completes
{
   [XF] public async Task the_code_after_the_await_runs_on_a_thread_pool_thread()
   {
      var release = new TaskCompletionSource();
#pragma warning disable VSTHRD002 // The blocking work run on the dedicated thread: a synchronous wait for the release.
      var running = Task.RunOnDedicatedThreadAsync(() => release.Task.Wait());
#pragma warning restore VSTHRD002
      var onAThreadPoolThreadAfterTheAwait = IsOnAThreadPoolThreadAfterAwaitingAsync(running);
      release.SetResult();
      (await onAThreadPoolThreadAfterTheAwait).Must().BeTrue();
   }

   static async Task<bool> IsOnAThreadPoolThreadAfterAwaitingAsync(Task task)
   {
      //review: ConfigureAwait(false) in a specification, which the specification conventions ask not to write: it is the await this
      //   specifies, the one that doesn't hop to the thread pool by itself, as caf would.
      await task.ConfigureAwait(false);
      return Thread.CurrentThread.IsThreadPoolThread;
   }
}
