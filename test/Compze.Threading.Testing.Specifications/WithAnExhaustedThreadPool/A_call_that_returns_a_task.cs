using Compze.Must;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Testing.Specifications.WithAnExhaustedThreadPool;

///<summary>Its task's work could still wait for a thread-pool thread, and the run would succeed.</summary>
[Collection(nameof(NonParallelCollection))]
public class A_call_that_returns_a_task
{
   [XF] public void is_refused_when_it_returns_a_Task() => IsRefused(() => Task.CompletedTask);
   [XF] public void is_refused_when_it_returns_a_Task_with_a_result() => IsRefused(() => Task.FromResult(42));
   [XF] public void is_refused_when_it_returns_a_ValueTask() => IsRefused(() => ValueTask.CompletedTask);
   [XF] public void is_refused_when_it_returns_a_ValueTask_with_a_result() => IsRefused(() => ValueTask.FromResult(42));
   [XF] public void is_refused_when_it_is_an_async_lambda() => IsRefused(async () => { await Task.Yield(); });

   static void IsRefused<TResult>(Func<TResult> call) =>
      Invoking(() => { _ = ExhaustedThreadPool.Run(call); }).Must().Throw<ArgumentException>().Which.Message.Must().Contain("Wait for the task in the call");
}
