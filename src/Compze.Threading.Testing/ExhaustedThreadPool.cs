using Compze.Internals.Contracts;

namespace Compze.Threading.Testing;

///<summary>Proves that a synchronous call needs no thread-pool thread: runs it while the thread pool is exhausted, every worker thread<br/>
/// occupied and none to be added, so that nothing at all can run on the pool. A call that finishes then needs no thread-pool thread, and<br/>
/// hides no wait for async work. One that needs a thread-pool thread can't finish, every time, not only now and then under load.</summary>
///<remarks><b>It exhausts the thread pool of the whole process.</b> Everything else in the process that needs the pool stalls meanwhile, other<br/>
/// tests included, so tests that use it must not run in parallel with any other test. The package's README.md shows how to do that in xUnit.</remarks>
///<remarks>Only one run can be in progress in the process at a time: another throws an <see cref="InvalidOperationException"/> at once.</remarks>
public static partial class ExhaustedThreadPool
{
   static readonly WaitTimeout DefaultTimeout = WaitTimeout.Seconds(10);

   ///<summary>Runs <paramref name="call"/> on a thread of its own while the thread pool is exhausted, and returns what it returned, or<br/>
   /// throws what it threw. Throws a <see cref="TimeoutException"/> if it is late: if it doesn't finish within <paramref name="timeout"/>.</summary>
   ///<param name="call">The synchronous call. It may not return a task, since that would prove nothing of the task's work: wait for the<br/>
   /// task in the call, as the code that calls it synchronously would.</param>
   ///<param name="timeout">How long the call may take: 10 seconds by default, far longer than most calls that need no thread-pool thread.</param>
   ///<param name="diagnoseLateCall">Collects evidence of why the call is late, such as a dump of the process. It is called with the<br/>
   /// call's thread once the call is late, while the pool is still exhausted, so it must need no thread-pool thread itself: it would wait for<br/>
   /// it forever. The function it returns is called after the pool is released, so that one may need the pool, and the text it returns is<br/>
   /// included in the <see cref="TimeoutException"/>'s message.</param>
   ///<exception cref="TimeoutException">The call was late. The message says whether it needed a thread-pool thread or was only slow: after<br/>
   /// <paramref name="diagnoseLateCall"/>, the pool stays exhausted for <paramref name="timeout"/> again, and once it is released, the call gets<br/>
   /// <paramref name="timeout"/> a last time. So a late call takes up to three times <paramref name="timeout"/>. If it finished by throwing,<br/>
   /// its exception is the <see cref="Exception.InnerException"/>.</exception>
   ///<exception cref="InvalidOperationException">The call never ran, since the pool couldn't be exhausted: another run was in progress, or<br/>
   /// something else kept the pool's worker threads busy.</exception>
   ///<exception cref="ArgumentException"><paramref name="call"/> returns a task.</exception>
   ///<remarks>It may be called on a thread-pool thread, which is then one of the occupied ones.</remarks>
   public static TResult Run<TResult>(Func<TResult> call, WaitTimeout? timeout = null, Func<Thread, Func<string>>? diagnoseLateCall = null)
   {
      Argument.NotNull(call)
              .Assert(!IsATask(typeof(TResult)), $"The call returns a {typeof(TResult).Name}, so its finishing proves nothing of the task's work. Wait for the task in the call, as the code that calls it synchronously would.");

      var callTimeout = timeout ?? DefaultTimeout;
      using var soleRun = new SoleRun();
      LateCall<TResult> lateCall;
      using(new Exhaustion())
      {
         var running = new DedicatedThreadCall<TResult>(call);
         if(running.TryAwaitFinish(callTimeout)) return running.Outcome.Result;
         lateCall = new LateCall<TResult>(running, callTimeout, diagnoseLateCall);
      }

      throw lateCall.ToExceptionAfterThePoolsRelease();
   }

   ///<summary>Runs <paramref name="call"/> as <see cref="Run{TResult}"/> does, for a call that returns nothing.</summary>
   public static void Run(Action call, WaitTimeout? timeout = null, Func<Thread, Func<string>>? diagnoseLateCall = null)
   {
      Argument.NotNull(call);
      Run(call.ToFunc(), timeout, diagnoseLateCall);
   }

   static bool IsATask(Type type) => typeof(Task).IsAssignableFrom(type)
                                  || type == typeof(ValueTask)
                                  || type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>);
}
