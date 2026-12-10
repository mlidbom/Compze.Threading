using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.TaskRunCE_.RunOnThreadPoolAsync;

///<summary><see cref="TaskRunCE"/>'s <c>Task.RunOnThreadPoolAsync&lt;TResult&gt;(Func&lt;TResult&gt;)</c>.</summary>
public class For_work_with_a_result
{
   static readonly InvalidOperationException TheFailure = new();

   [XF] public async Task its_task_gives_the_result() => (await Task.RunOnThreadPoolAsync(() => 42)).Must().Be(42);

   [XF] public async Task runs_it_on_a_thread_pool_thread() => (await Task.RunOnThreadPoolAsync(() => Thread.CurrentThread.IsThreadPoolThread)).Must().BeTrue();

   [XF] public async Task its_task_fails_with_the_exception_the_work_throws() =>
      (await InvokingAsync(() => Task.RunOnThreadPoolAsync(FailsBeforeItHasAResult)).Must().ThrowAsync<InvalidOperationException>()).Which.Must().Be(TheFailure);

   static int FailsBeforeItHasAResult() => throw TheFailure;
}
