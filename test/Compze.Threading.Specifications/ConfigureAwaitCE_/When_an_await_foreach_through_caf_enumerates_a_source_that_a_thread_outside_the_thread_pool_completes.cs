using System.Threading.Tasks.Sources;
using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;
using Xunit;

namespace Compze.Threading.Specifications.ConfigureAwaitCE_;

///<summary>An <c>await foreach</c> through <see cref="ConfigureAwaitCE"/>'s caf, over a source whose enumerator a thread outside the<br/>
/// thread pool completes, each step and the disposal at the end of the loop: the code after each runs on a thread-pool thread. With<br/>
/// <c>ConfigureAwait(false)</c> it would run on the completing thread.</summary>
public class When_an_await_foreach_through_caf_enumerates_a_source_that_a_thread_outside_the_thread_pool_completes
{
   static CancellationToken Cancellation => TestContext.Current.CancellationToken;

   [XF] public async Task each_step_runs_on_a_thread_pool_thread() =>
      (await EachStepIsOnAThreadPoolThreadAsync(Source.caf())).Must().SequenceEqual([true, true, true]);

   [XF] public async Task after_the_loop_disposes_the_enumerator_the_code_runs_on_a_thread_pool_thread() =>
      (await IsOnAThreadPoolThreadAfterTheLoopAsync(Source.caf())).Must().BeTrue();

   [XF] public async Task with_a_cancellation_token_each_step_runs_on_a_thread_pool_thread() =>
      (await EachStepIsOnAThreadPoolThreadAsync(Source.WithCancellation(Cancellation).caf())).Must().SequenceEqual([true, true, true]);

   [XF] public async Task with_a_cancellation_token_after_the_loop_disposes_the_enumerator_the_code_runs_on_a_thread_pool_thread() =>
      (await IsOnAThreadPoolThreadAfterTheLoopAsync(Source.WithCancellation(Cancellation).caf())).Must().BeTrue();

   static IAsyncEnumerable<int> Source => new SourceThatAThreadOutsideThePoolCompletes();

   static async Task<IReadOnlyList<bool>> EachStepIsOnAThreadPoolThreadAsync(AsyncEnumerableResumingOnTheThreadPool<int> source)
   {
      List<bool> eachStep = [];
      await foreach(var _ in source) eachStep.Add(Thread.CurrentThread.IsThreadPoolThread);
      return eachStep;
   }

   static async Task<bool> IsOnAThreadPoolThreadAfterTheLoopAsync(AsyncEnumerableResumingOnTheThreadPool<int> source)
   {
      await foreach(var _ in source) {}
      return Thread.CurrentThread.IsThreadPoolThread;
   }

   ///<summary>Three items, each step of which, and the disposal at the end, a thread of its own completes once the loop has suspended<br/>
   /// on it: once the await has registered its continuation. The completion runs that continuation synchronously, on that thread, as<br/>
   /// <see cref="ManualResetValueTaskSourceCore{TResult}"/> does by default, so that without caf the loop would go on there.</summary>
   sealed class SourceThatAThreadOutsideThePoolCompletes : IAsyncEnumerable<int>, IAsyncEnumerator<int>, IValueTaskSource<bool>, IValueTaskSource
   {
      const int ItemCount = 3;
      ManualResetValueTaskSourceCore<bool> _completion;
      bool _hasAnotherItem;

      public IAsyncEnumerator<int> GetAsyncEnumerator(CancellationToken cancellationToken = default) => this;

      public int Current { get; private set; }

      public ValueTask<bool> MoveNextAsync()
      {
         _hasAnotherItem = Current < ItemCount;
         if(_hasAnotherItem) Current++;
         _completion.Reset();
         return new ValueTask<bool>(this, _completion.Version);
      }

      public ValueTask DisposeAsync()
      {
         _completion.Reset();
         return new ValueTask(this, _completion.Version);
      }

      public ValueTaskSourceStatus GetStatus(short token) => _completion.GetStatus(token);

      public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
      {
         _completion.OnCompleted(continuation, state, token, flags);
         new Thread(() => _completion.SetResult(_hasAnotherItem)).Start();
      }

      public bool GetResult(short token) => _completion.GetResult(token);

      void IValueTaskSource.GetResult(short token) => _completion.GetResult(token);
   }
}
