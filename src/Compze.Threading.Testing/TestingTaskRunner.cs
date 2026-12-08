using System.Runtime.ExceptionServices;
using Compze.Threading.ResourceAccess;
using Compze.Threading.Tasks;

namespace Compze.Threading.Testing;

///<summary>
/// Runs and monitors the actors of a test: synchronous actions on dedicated threads, async functions on the thread pool.<br/>
/// On dispose, rethrows the exception of the actor that failed, or throws an <see cref="AggregateException"/> of every failed actor's<br/>
/// exception when several failed, or a <see cref="TimeoutException"/> if they don't all complete within the timeout.</summary>
///<remarks>A test's actors typically block, at a gate or in the code under test. A synchronous action that blocks on a thread-pool thread parks a thread<br/>
/// the code under test may need to run on, so it gets a dedicated thread instead. An async function holds no thread while it awaits, so it runs on the thread pool.</remarks>
///<remarks>The runner observes each actor's task, so <see cref="Start(Action)"/> returns none. A test that awaits one actor itself, such as with a timeout of<br/>
/// its own, runs it with <see cref="RunAsync(Action)"/>, which the runner observes too.</remarks>
public sealed partial class TestingTaskRunner(TimeSpan timeout) : IDisposable, IAsyncDisposable
{
   readonly IThreadShared<List<Actor>> _actors = IThreadShared.New<List<Actor>>([]);
   long _failureCount;
   readonly TimeSpan _timeout = timeout;

   ///<summary>Returns an instance that throws an exception on <see cref="Dispose"/> if all tasks do not complete within <paramref name="timeout"/></summary>
   public static TestingTaskRunner WithTimeout(TimeSpan timeout) => new(timeout);

   ///<summary>Starts the supplied action on a dedicated thread, outside the thread pool. Throws its exception, if it fails, on <see cref="Dispose"/>.</summary>
   public void Start(Action action) => _ = RunAsync(action);

   ///<summary>Like <see cref="Start(Action)"/>, and returns the action's <see cref="Task"/>, for a test that awaits it.</summary>
   public Task RunAsync(Action action)
   {
      var actor = new Actor(action, NextFailureOrder);
      _actors.Locked(it => it.Add(actor));
      return actor.Task;
   }

   ///<summary>Starts each of the supplied actions on a dedicated thread, outside the thread pool. Throws the exceptions of those that fail on <see cref="Dispose"/>.</summary>
   public void Start(params Action[] actions)
   {
      foreach(var action in actions) Start(action);
   }

   ///<summary>Starts the supplied async function on the thread pool. Throws its exception, if it fails, on <see cref="Dispose"/>.</summary>
   public void Start(Func<Task> asyncFunction) => _ = RunAsync(asyncFunction);

   ///<summary>Like <see cref="Start(Func{Task})"/>, and returns the function's <see cref="Task"/>, for a test that awaits it.</summary>
   public Task RunAsync(Func<Task> asyncFunction)
   {
      var actor = new Actor(asyncFunction, NextFailureOrder);
      _actors.Locked(it => it.Add(actor));
      return actor.Task;
   }

   ///<summary>Starts each of the supplied async functions on the thread pool. Throws the exceptions of those that fail on <see cref="Dispose"/>.</summary>
   public void Start(params Func<Task>[] asyncFunctions)
   {
      foreach(var asyncFunction in asyncFunctions) Start(asyncFunction);
   }

   ///<summary>Waits for all the registered tasks to complete and throws if any failed or the timeout expires: the failed actor's<br/>
   /// exception, or, when several failed, an <see cref="AggregateException"/> of all their exceptions, in the order they failed.</summary>
   public void Dispose()
   {
      var actors = _actors.Locked(it => it.ToArray());
      var failuresOnEntry = Interlocked.Read(ref _failureCount);
      SynchronousActorWait.WaitForAll(actors, _timeout);
      ThrowTheFailuresOf(actors, failuresOnEntry);
   }

   ///<summary>Awaits all the registered tasks, holding no thread, and throws as <see cref="Dispose"/> does.</summary>
   public async ValueTask DisposeAsync()
   {
      var actors = _actors.Locked(it => it.ToArray());
      var failuresOnEntry = Interlocked.Read(ref _failureCount);
      await Task.WhenAll(actors.Select(it => it.Task)).WaitAsync(_timeout).caf(ConfigureAwaitOptions.SuppressThrowing);
      if(actors.Any(it => !it.Task.IsCompleted))
      {
         _ = ObserveActorsAfterTimeoutAsync(actors);
         throw new TimeoutException($"The actors of the {nameof(TestingTaskRunner)} did not all complete within {_timeout}.");
      }
      ThrowTheFailuresOf(actors, failuresOnEntry);
   }

   ///<summary>Disposal has already timed out. Observe the actors’ eventual exceptions even when the caller never disposes again.</summary>
   static async Task ObserveActorsAfterTimeoutAsync(Actor[] actors) =>
      await Task.WhenAll(actors.Select(it => it.Task)).caf(ConfigureAwaitOptions.SuppressThrowing);

   long NextFailureOrder() => Interlocked.Increment(ref _failureCount);

   ///<summary>Throws for every actor that didn't run to its end: those already failed when disposal began in the order they were<br/>
   /// registered, then those that failed while it waited in the order they failed. One alone is rethrown as it was thrown; several<br/>
   /// are thrown together, as an <see cref="AggregateException"/>. An actor that was cancelled counts as a <see cref="TaskCanceledException"/>.</summary>
   static void ThrowTheFailuresOf(Actor[] actors, long failuresOnEntry)
   {
      Exception[] failures = [..actors.Where(it => !it.Task.IsCompletedSuccessfully)
                                      .OrderBy(it => it.FailureOrder <= failuresOnEntry ? 0 : it.FailureOrder)
                                      .SelectMany(TheFailuresOf)];
      switch(failures)
      {
         case []: return;
         case [var theOnlyFailure]: ExceptionDispatchInfo.Throw(theOnlyFailure); break;
         default: throw new AggregateException($"{failures.Length} actors of the {nameof(TestingTaskRunner)} failed.", failures);
      }

      static IEnumerable<Exception> TheFailuresOf(Actor actor) =>
         actor.Task.Exception is {} failed ? failed.InnerExceptions : [new TaskCanceledException(actor.Task)];
   }
}
