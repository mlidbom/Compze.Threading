using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;

namespace Compze.Threading.Specifications.TaskRunCE_.RunOnThreadPoolAsync;

///<summary>The waits in which <see cref="Task.Run(Action)"/> runs the work on the waiting thread, about 4 times in 5: see<br/>
/// <see cref="TaskRunCE"/>. Each is repeated, so that work run inline even now and then fails it.</summary>
public class When_a_thread_pool_thread_waits_for_its_task_synchronously_at_once
{
   const int Repetitions = 50;

#pragma warning disable VSTHRD002 // Waiting synchronously, as a thread-pool thread, is the case this specifies.
   [XF] public async Task by_Wait_the_work_never_runs_on_the_waiting_thread() =>
      (await RunsOnTheWaitingThreadAsync(task => task.Wait())).Must().Be(0);

   [XF] public async Task by_Result_the_work_never_runs_on_the_waiting_thread() =>
      (await RunsOnTheWaitingThreadAsync(task => _ = task.Result)).Must().Be(0);

   [XF] public async Task by_GetAwaiter_GetResult_the_work_never_runs_on_the_waiting_thread() =>
      (await RunsOnTheWaitingThreadAsync(task => task.GetAwaiter().GetResult())).Must().Be(0);

   [XF] public async Task by_Task_WaitAll_the_work_never_runs_on_the_waiting_thread() =>
      (await RunsOnTheWaitingThreadAsync(task => Task.WaitAll(task))).Must().Be(0);

   ///<summary>In how many of <see cref="Repetitions"/> runs the work ran on the thread that started it and at once waited for it by<br/>
   /// <paramref name="waitSynchronously"/>: a thread-pool thread.</summary>
   static async Task<int> RunsOnTheWaitingThreadAsync(Action<Task<int>> waitSynchronously)
   {
      var runsOnTheWaitingThread = 0;
      for(var repetition = 0; repetition < Repetitions; repetition++)
      {
         var ranOnTheWaitingThread = await Task.RunOnThreadPoolAsync(() =>
         {
            var working = Task.RunOnThreadPoolAsync(() => Environment.CurrentManagedThreadId);
            waitSynchronously(working);
            return working.Result == Environment.CurrentManagedThreadId;
         });
         if(ranOnTheWaitingThread) runsOnTheWaitingThread++;
      }
      return runsOnTheWaitingThread;
   }
#pragma warning restore VSTHRD002
}
