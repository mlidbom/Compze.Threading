using Compze.Threading.Tasks;

namespace Compze.Threading.Testing._private;

///<summary>Ways of starting a task that the BCL's <see cref="Task.Run(Action)"/> doesn't guarantee: on another thread than the caller's,<br/>
/// with its continuations never run inline. Copied from Compze.Internals.SystemCE, which this package doesn't depend on.</summary>
static class TaskCE
{
   ///<summary>Starts <paramref name="asyncFunction"/> on a thread-pool thread, guaranteed not inline on the caller, and returns a task that<br/>
   /// completes when the whole async work does, not when its synchronous prefix returns. Continuations of the task run asynchronously.</summary>
   internal static async Task RunAsync(Func<Task> asyncFunction) => await (await RunAsync<Task>(asyncFunction).caf()).caf();

   static Task<TResult> RunAsync<TResult>(Func<TResult> function)
   {
      var taskCompletionSource = new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously);

      ThreadPool.QueueUserWorkItem(_ =>
                                   {
                                      try
                                      {
                                         taskCompletionSource.SetResult(function());
                                      }
#pragma warning disable CA1031 // The exception is the task's result: the task's awaiter rethrows it.
                                      catch(Exception exception)
                                      {
#pragma warning restore CA1031
                                         taskCompletionSource.SetException(exception);
                                      }
                                   },
                                   null);

      return taskCompletionSource.Task;
   }

   ///<summary>Runs <paramref name="action"/> on a thread of its own, not a thread-pool thread: for blocking work an async caller<br/>
   /// must await. The code after an await of the task runs on the thread pool, never on that thread.</summary>
   ///<remarks>Every pool thread parked in a blocking wait leaves one fewer to run the async continuations of the code under test,<br/>
   /// and the pool adds threads slowly, about one or two a second; this costs a thread instead.</remarks>
   internal static Task RunOnDedicatedThreadAsync(Action action) =>
      Task.Factory.StartNew(action,
                            CancellationToken.None,
                            TaskCreationOptions.LongRunning | TaskCreationOptions.DenyChildAttach | TaskCreationOptions.RunContinuationsAsynchronously,
                            TaskScheduler.Default);
}
