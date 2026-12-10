using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.TaskRunCE_.RunOnDedicatedThreadAsync;

///<summary><see cref="TaskRunCE"/>'s <c>Task.RunOnDedicatedThreadAsync&lt;TResult&gt;(Func&lt;TResult&gt;)</c>.</summary>
public class For_blocking_work_with_a_result
{
   static readonly InvalidOperationException TheFailure = new();

   [XF] public async Task its_task_gives_the_result() => (await Task.RunOnDedicatedThreadAsync(() => 42)).Must().Be(42);

   [XF] public async Task runs_it_on_a_thread_outside_the_thread_pool() =>
      (await Task.RunOnDedicatedThreadAsync(() => Thread.CurrentThread.IsThreadPoolThread)).Must().BeFalse();

   [XF] public async Task its_task_fails_with_the_exception_the_work_throws() =>
      (await InvokingAsync(() => Task.RunOnDedicatedThreadAsync(FailsBeforeItHasAResult)).Must().ThrowAsync<InvalidOperationException>()).Which.Must().Be(TheFailure);

   static int FailsBeforeItHasAResult() => throw TheFailure;
}
