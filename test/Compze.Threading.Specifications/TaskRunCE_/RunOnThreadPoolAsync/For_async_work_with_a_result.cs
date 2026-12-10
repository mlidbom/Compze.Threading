using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;

namespace Compze.Threading.Specifications.TaskRunCE_.RunOnThreadPoolAsync;

///<summary><see cref="TaskRunCE"/>'s <c>Task.RunOnThreadPoolAsync&lt;TResult&gt;(Func&lt;Task&lt;TResult&gt;&gt;)</c>.</summary>
public class For_async_work_with_a_result
{
   [XF] public async Task its_task_gives_the_result_of_the_whole_async_work()
   {
      Task<int> running = Task.RunOnThreadPoolAsync(async () =>
      {
         await Task.Yield();
         return 42;
      });
      (await running).Must().Be(42);
   }
}
