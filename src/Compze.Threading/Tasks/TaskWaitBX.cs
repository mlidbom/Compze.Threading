namespace Compze.Threading.Tasks;

///<summary>Waits for a <see cref="Task"/> that are missing from the BCL: <see cref="TryWaitAsync"/>, a wait of at most a<br/>
/// <see cref="WaitTimeout"/> that says whether the task finished.</summary>
public static class TaskWaitBX
{
   //Not TaskBX, as the convention for a type's extensions would have it: a public TaskBX here would be ambiguous in each file that
   //also imports another TaskBX, such as Compze.Internals.SystemBX's.

   extension(Task @this)
   {
      ///<summary>Waits, holding no thread, until this task finishes or <paramref name="waitTimeout"/> expires, and returns whether it finished:<br/>
      /// <c>if(!await exited.TryWaitAsync(WaitTimeout.Seconds(2))) Abort();</c>. A timeout is an outcome here, not a failure: nothing is<br/>
      /// thrown for it, and nothing is left running once it returns.</summary>
      ///<remarks>
      /// <para>
      /// A task that failed or was canceled has finished too: it returns true, and throws neither the task's exception nor an<br/>
      /// <see cref="OperationCanceledException"/> for it. Await the task to see how it finished: as an await does, this wait counts<br/>
      /// the task's failure as observed, so a failure that no one awaits the task for raises no<br/>
      /// <see cref="TaskScheduler.UnobservedTaskException"/>.
      /// </para>
      /// <para>
      /// <paramref name="cancellationToken"/> ends the wait with an <see cref="OperationCanceledException"/>, as it ends<br/>
      /// <see cref="IAwaitableCriticalSection.TryAwaitAsync"/>'s, unless the task has finished by then.
      /// </para>
      /// <para>
      /// For a <see cref="Task{TResult}"/> too: once it returns true, <c>await task</c> gives the result at once.
      /// </para>
      /// <para>
      /// Why: the BCL's <see cref="Task.WaitAsync(TimeSpan)"/> throws a <see cref="TimeoutException"/> where a timeout is an expected<br/>
      /// outcome, and racing the task against a delay, <c>await Task.WhenAny(task, Task.Delay(timeout))</c>, leaves the delay's timer<br/>
      /// running once the task has won: what the .NET SDK's warning CA2027 flags.
      /// </para>
      ///</remarks>
      public async Task<bool> TryWaitAsync(WaitTimeout waitTimeout, CancellationToken cancellationToken = default)
      {
         await @this.WaitAsync(waitTimeout.Value, cancellationToken).caf(ConfigureAwaitOptions.SuppressThrowing);
         if(@this.IsCompleted) return true;
         cancellationToken.ThrowIfCancellationRequested();
         return false;
      }
   }
}
