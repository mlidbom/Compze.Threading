using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;

namespace Compze.Threading.Specifications.TaskRunCE_.RunOnDedicatedThreadAsync;

///<summary>A wait in which <see cref="Task.Run(Action)"/> often runs the work on the waiting thread: see <see cref="TaskRunCE"/>.</summary>
public class When_a_thread_pool_thread_waits_for_its_task_synchronously_at_once
{
   [XF] public async Task the_work_runs_on_a_thread_outside_the_thread_pool() =>
      (await Task.RunOnThreadPoolAsync(WhetherTheWorkRanOnAThreadPoolThread)).Must().BeFalse();

   static bool WhetherTheWorkRanOnAThreadPoolThread()
   {
#pragma warning disable VSTHRD002 // Waiting synchronously, as a thread-pool thread, is the case this specifies.
      return Task.RunOnDedicatedThreadAsync(() => Thread.CurrentThread.IsThreadPoolThread).Result;
#pragma warning restore VSTHRD002
   }
}
