using System.ComponentModel;

namespace Compze.Threading.Tasks;

///<summary>
/// Two ways to run work on another thread than the caller's, as a <see cref="Task"/>, written as the BCL's <see cref="Task.Run(Action)"/><br/>
/// is, as static members of <see cref="Task"/>:<br/>
/// - <c>Task.RunOnThreadPoolAsync(work)</c> runs work on a thread-pool thread, as <see cref="Task.Run(Action)"/> does, but never on the<br/>
///   caller's thread, which <see cref="Task.Run(Action)"/> sometimes does;<br/>
/// - <c>Task.RunOnDedicatedThreadAsync(blockingWork)</c> runs blocking work on a thread of its own, so that it holds no thread-pool thread<br/>
///   while it blocks.
///</summary>
///<remarks>
/// When <see cref="Task.Run(Action)"/> runs work on the caller's thread: by task inlining. A thread-pool thread that starts work with<br/>
/// <see cref="Task.Run(Action)"/> queues it to a queue of that thread's own. If the thread then waits for the task synchronously, with<br/>
/// <see cref="Task.Wait()"/>, <see cref="Task{TResult}.Result"/>, <c>GetAwaiter().GetResult()</c> or <see cref="Task.WaitAll(Task[])"/>,<br/>
/// with no timeout and no cancellation token, before another thread has taken the work from that queue, the wait takes the work back and<br/>
/// runs it on the waiting thread instead of blocking. On .NET 11, about 4 of 5 such waits ran the work inline (2,000 runs of each wait,<br/>
/// 2026-12-10). Nothing else does: not a wait with a timeout or a cancellation token, not <see cref="Task.WaitAny(Task[])"/>, not an<br/>
/// await, and not a caller outside the thread pool, whose work goes to the pool's shared queue.<br/>
/// Work that must run on another thread than the caller's then runs on the caller's, and nothing says so: code that takes a lock on<br/>
/// another thread, to show that the caller's lock keeps it out, takes it on the caller's own thread instead, where the lock lets it in.
///</remarks>
public static class TaskRunBX
{
   //review-naming: TaskRunBX, Task.RunOnThreadPoolAsync and Task.RunOnDedicatedThreadAsync, and their parameters work, asyncWork and
   //   blockingWork. They were TaskCE.RunAsync and TaskCE.RunOnDedicatedThreadAsync in Compze.Internals.SystemCE. Static members of Task now,
   //   as Task.Run is, so that they show beside it, and callers never write this type's sname: a public TaskBX here would make TaskBX
   //   ambiguous in each file that imports this namespace and another bux's TaskBX, such as Compze.Internals.SystemCE's TaskCE once Compze
   //   marks it BX. RunOnThreadPoolAsync, not RunAsync, to pair with
   //   RunOnDedicatedThreadAsync, and to say where the work runs. Chosen without asking (2026-12-10).

   extension(Task)
   {
      ///<summary>Runs <paramref name="work"/> on a thread-pool thread, never on the caller's thread, however the caller waits for the task:<br/>
      /// unlike <see cref="Task.Run(Action)"/>, which often runs it on the caller's own thread when a thread-pool thread starts it and waits for<br/>
      /// it synchronously at once. See <see cref="TaskRunBX"/>.</summary>
      ///<remarks>The work goes to the thread pool as a work item of its own, which completes the task returned: a task with no work of its<br/>
      /// own, which a wait has nothing to run inline. What that costs: a caller that waits for it synchronously while every thread-pool<br/>
      /// thread is busy waits until the pool has a thread for it, where inlining would have run it at once.</remarks>
      public static Task RunOnThreadPoolAsync(Action work)
      {
         var completion = new TaskCompletionSource();
         ThreadPool.QueueUserWorkItem(_ =>
         {
            try
            {
               work();
               completion.SetResult();
            }
#pragma warning disable CA1031 // The exception is the task's outcome: an await of the task throws it.
            catch(Exception exception)
#pragma warning restore CA1031
            {
               completion.SetException(exception);
            }
         });
         return completion.Task;
      }

      ///<summary>Runs <paramref name="work"/> on a thread-pool thread, never on the caller's thread, and gives its result: see<br/>
      /// <see cref="RunOnThreadPoolAsync(Action)"/>.</summary>
      public static Task<TResult> RunOnThreadPoolAsync<TResult>(Func<TResult> work)
      {
         var completion = new TaskCompletionSource<TResult>();
         ThreadPool.QueueUserWorkItem(_ =>
         {
            try
            {
               completion.SetResult(work());
            }
#pragma warning disable CA1031 // The exception is the task's outcome: an await of the task throws it.
            catch(Exception exception)
#pragma warning restore CA1031
            {
               completion.SetException(exception);
            }
         });
         return completion.Task;
      }

      ///<summary>Starts <paramref name="asyncWork"/> on a thread-pool thread, never on the caller's thread, and returns a task that completes<br/>
      /// as the whole async work does, not as its first await is reached: with its exceptions, or canceled. See<br/>
      /// <see cref="RunOnThreadPoolAsync(Action)"/>.</summary>
      public static Task RunOnThreadPoolAsync(Func<Task> asyncWork) => Task.RunOnThreadPoolAsync<Task>(asyncWork).Unwrap();

      ///<summary>Starts <paramref name="asyncWork"/> on a thread-pool thread, never on the caller's thread, and returns a task that gives the<br/>
      /// result of the whole async work: see <see cref="RunOnThreadPoolAsync(Func{Task})"/>.</summary>
      public static Task<TResult> RunOnThreadPoolAsync<TResult>(Func<Task<TResult>> asyncWork) => Task.RunOnThreadPoolAsync<Task<TResult>>(asyncWork).Unwrap();

      ///<summary>Runs <paramref name="blockingWork"/> on a thread of its own, not a thread-pool thread: for blocking work that an async caller<br/>
      /// must await, such as a wait on a synchronization primitive that has no async form. The code after an await of the task never runs on<br/>
      /// that thread, however it is awaited.</summary>
      ///<remarks>
      /// Why: the thread pool keeps only about as many threads as the machine has processors, and adds more slowly, about one or two a<br/>
      /// second. Every pool thread parked in a blocking wait leaves one fewer to run every async continuation in the process: a few parked<br/>
      /// at once and continuations wait seconds for a thread. This costs a thread instead.<br/>
      /// Why the code after an await doesn't run on that thread: an await resumes on the thread that completed the task it awaits, unless the<br/>
      /// task runs its continuations asynchronously, as this one does. The thread ends once its work is done, and Windows cancels the I/O a<br/>
      /// thread began when it ends. <c>ConfigureAwait(false)</c> doesn't help: it only declines to resume on a captured<br/>
      /// <see cref="SynchronizationContext"/>.<br/>
      /// The thread is started at once, so a synchronous wait for the task never runs the work inline on the waiting thread either.
      ///</remarks>
      public static Task RunOnDedicatedThreadAsync(Action blockingWork)
      {
         //refactor: Compze.DbPool keeps a copy of this, DedicatedThread in Compze.DbPool._internal.Tasks: a fix here is a fix there. Its
         //   todo:compze waited for Compze.Threading to offer this publicly: once DbPool takes a Compze.Threading that does, its copy goes.
         return Task.Factory.StartNew(blockingWork, CancellationToken.None, DedicatedThread, TaskScheduler.Default);
      }

      ///<summary>Runs <paramref name="blockingWork"/> on a thread of its own, not a thread-pool thread, and gives its result: see<br/>
      /// <see cref="RunOnDedicatedThreadAsync(Action)"/>.</summary>
      public static Task<TResult> RunOnDedicatedThreadAsync<TResult>(Func<TResult> blockingWork) =>
         Task.Factory.StartNew(blockingWork, CancellationToken.None, DedicatedThread, TaskScheduler.Default);

      ///<summary>Refuses async work at compile time: only the part of an async lambda before its first await would run on the dedicated<br/>
      /// thread, the rest on the thread pool, and the task returned would complete when that first part did.</summary>
      ///<remarks>Without it, an async lambda binds to <see cref="RunOnDedicatedThreadAsync{TResult}(Func{TResult})"/> as a function returning a<br/>
      /// <see cref="Task"/>, and compiles without complaint.</remarks>
      [Obsolete(AsyncWorkNeedsNoDedicatedThread, error: true)]
      [EditorBrowsable(EditorBrowsableState.Never)]
      public static Task RunOnDedicatedThreadAsync(Func<Task> asyncWork) => throw new NotSupportedException(AsyncWorkNeedsNoDedicatedThread);

      ///<summary>Refuses async work with a result at compile time: see <see cref="RunOnDedicatedThreadAsync(Func{Task})"/>.</summary>
      [Obsolete(AsyncWorkNeedsNoDedicatedThread, error: true)]
      [EditorBrowsable(EditorBrowsableState.Never)]
      public static Task<TResult> RunOnDedicatedThreadAsync<TResult>(Func<Task<TResult>> asyncWork) => throw new NotSupportedException(AsyncWorkNeedsNoDedicatedThread);
   }

   const TaskCreationOptions DedicatedThread = TaskCreationOptions.LongRunning | TaskCreationOptions.DenyChildAttach | TaskCreationOptions.RunContinuationsAsynchronously;

   const string AsyncWorkNeedsNoDedicatedThread = "Async work holds no thread while it waits: await it, rather than running it on a dedicated thread.";
}
