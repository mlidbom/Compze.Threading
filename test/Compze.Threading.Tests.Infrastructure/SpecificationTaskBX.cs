using Compze.Threading;
using Compze.Threading.Tasks;

namespace Compze.Threading.Tests.Infrastructure;

///<summary>Awaiting, in an async specification, a task that must complete in time, without what it completes with failing the specification.</summary>
public static class SpecificationTaskBX
{
   extension(Task @this)
   {
      ///<summary>Awaits this task's completion, however it completes, within <paramref name="patience"/>: a failure or cancellation is an outcome the<br/>
      /// specification asserts on afterwards, not one this throws. Throws a <see cref="TimeoutException"/> if the task does not complete in time.</summary>
      public async Task AwaitCompletionWithinAsync(WaitTimeout patience)
      {
         if(!await @this.TryWaitAsync(patience).caf()) throw new TimeoutException($"The task did not complete within {patience}.");
      }
   }
}
