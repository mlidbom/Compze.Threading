using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.TaskRunCE_.RunOnDedicatedThreadAsync;

///<summary><see cref="TaskRunCE"/>'s <c>Task.RunOnDedicatedThreadAsync(Action)</c>. With every thread-pool thread held,<br/>
/// <c>WithEveryThreadPoolThreadHeld.Work_on_a_dedicated_thread</c> specifies it further.</summary>
public class For_blocking_work_without_a_result
{
   static readonly InvalidOperationException TheFailure = new();

   [XF] public async Task runs_it_on_a_thread_outside_the_thread_pool()
   {
      var onAThreadPoolThread = true;
      await Task.RunOnDedicatedThreadAsync(() => { onAThreadPoolThread = Thread.CurrentThread.IsThreadPoolThread; });
      onAThreadPoolThread.Must().BeFalse();
   }

   [XF] public async Task its_task_fails_with_the_exception_the_work_throws() =>
      (await InvokingAsync(() => Task.RunOnDedicatedThreadAsync(Fails)).Must().ThrowAsync<InvalidOperationException>()).Which.Must().Be(TheFailure);

   static void Fails() => throw TheFailure;
}
