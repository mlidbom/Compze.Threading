using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;

using static Compze.Threading.Specifications.TestInfrastructure.ConsumerBuild;

namespace Compze.Threading.Specifications.TaskRunCE_.RunOnDedicatedThreadAsync;

///<summary>Async work passed to <c>Task.RunOnDedicatedThreadAsync</c> is refused at compile time: only the part of an async lambda before<br/>
/// its first await would run on the dedicated thread, and the task returned would complete when that part did. The overloads that refuse<br/>
/// it: <see cref="TaskRunCE.RunOnDedicatedThreadAsync(Func{Task})"/> and<br/>
/// <see cref="TaskRunCE.RunOnDedicatedThreadAsync{TResult}(Func{Task{TResult}})"/>.</summary>
public class A_consumers_build
{
   const string TheRefusal = "Async work holds no thread while it waits: await it, rather than running it on a dedicated thread.";

   [XF] public void refuses_async_work() =>
      ErrorsCompiling("""
                      static Task UseAsync() => Task.RunOnDedicatedThreadAsync(async () => await Task.Yield());
                      """).Must().SequenceEqual([$"CS0619: 'TaskRunCE.extension(Task).RunOnDedicatedThreadAsync(Func<Task>)' is obsolete: '{TheRefusal}'"]);

   [XF] public void refuses_async_work_with_a_result() =>
      ErrorsCompiling("""
                      static Task<int> UseAsync() => Task.RunOnDedicatedThreadAsync(async () =>
                      {
                         await Task.Yield();
                         return 42;
                      });
                      """).Must().SequenceEqual([$"CS0619: 'TaskRunCE.extension(Task).RunOnDedicatedThreadAsync<TResult>(Func<Task<TResult>>)' is obsolete: '{TheRefusal}'"]);

   [XF] public void accepts_blocking_work_with_and_without_a_result() =>
      ErrorsCompiling("""
                      static Task UseAsync() => Task.RunOnDedicatedThreadAsync(() => GC.Collect());
                      static Task<int> UseAResultAsync() => Task.RunOnDedicatedThreadAsync(() => 42);
                      """).Must().BeEmpty();
}
