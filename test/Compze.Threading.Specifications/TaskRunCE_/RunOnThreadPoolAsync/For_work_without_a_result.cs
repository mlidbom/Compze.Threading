using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.TaskRunCE_.RunOnThreadPoolAsync;

///<summary><see cref="TaskRunCE"/>'s <c>Task.RunOnThreadPoolAsync(Action)</c>.</summary>
public class For_work_without_a_result
{
   static readonly InvalidOperationException TheFailure = new();

   [XF] public async Task runs_it_on_a_thread_pool_thread()
   {
      var onAThreadPoolThread = false;
      await Task.RunOnThreadPoolAsync(() => { onAThreadPoolThread = Thread.CurrentThread.IsThreadPoolThread; });
      onAThreadPoolThread.Must().BeTrue();
   }

   [XF] public async Task its_task_fails_with_the_exception_the_work_throws() =>
      (await InvokingAsync(() => Task.RunOnThreadPoolAsync(Fails)).Must().ThrowAsync<InvalidOperationException>()).Which.Must().Be(TheFailure);

   static void Fails() => throw TheFailure;
}
