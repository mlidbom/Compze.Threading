# Compze.Threading.Testing

Observe and deterministically coordinate threads in your tests. Trigger that race condition every single test run. Say goodby to Thread.Sleep + Prayer. `IThreadGate` gives complete control and observability. `ExhaustedThreadPool` proves that a synchronous call hides no wait for a thread-pool thread.

## ThreadGate

An `IThreadGate` is a point that threads pass through by calling `AwaitPassThrough()`. The gate can be **open** (threads pass immediately) or **closed** (threads block until released). Either way, every pass-through is counted and observable.

### Creating Gates

```csharp
// Closed gate — threads calling AwaitPassThrough() will block
var closedGate = IThreadGate.NewClosed(WaitTimeout.Seconds(5), "closedGate");

// Open gate — threads pass through immediately (useful as instrumentation)
var openGate = IThreadGate.NewOpen(WaitTimeout.Seconds(5), "openGate");
```

The timeout is how long awaiting operations will wait before throwing. The name appears in diagnostics and logging.

### Two Mental Models

#### 1. Gate as Barrier

A **closed** gate blocks threads. You control exactly when and how many pass.

```csharp
var gate = IThreadGate.NewClosed(WaitTimeout.Seconds(5), "barrier");

// Threads block at `AwaitPassThrough`
runner.Start(() => { gate.AwaitPassThrough(); DoWork(); });
runner.Start(() => { gate.AwaitPassThrough(); DoWork(); });

// Wait until both threads are queued
gate.AwaitQueueLengthEqualTo(2);

// Release them one at a time
gate.AwaitLetOneThreadPassThrough();   // one runs DoWork
gate.AwaitLetOneThreadPassThrough();   // the second thread runs DoWork

// Or release all at once
gate.Open();
```

`AwaitLetOneThreadPassThrough()` deterministically lets exactly one thread pass the gate. The call blocks until that thread has actually passed and returns its `ThreadSnapshot`.

#### 2. Gate as Instrumentation Point

An **open** gate lets threads through immediately but still records every pass-through. This lets you observe when code reaches a specific point without affecting its flow.

```csharp
var beforeWork = IThreadGate.NewOpen(WaitTimeout.Seconds(5), "beforeWork");
var afterWork  = IThreadGate.NewOpen(WaitTimeout.Seconds(5), "afterWork");

runner.Start(() =>
{
   beforeWork.AwaitPassThrough();
   DoSomethingThatMightBlock();
   afterWork.AwaitPassThrough();
});

// Deterministically confirm the thread has entered DoSomethingThatMightBlock
beforeWork.AwaitPassedThroughCountEqualTo(1);

// Prove it hasn't finished yet (bounded negative assertion)
afterWork.TryAwaitPassedThroughCountEqualTo(1, WaitTimeout.Milliseconds(50)).Must().BeFalse();

// Now trigger whatever should unblock it
TriggerUnblock();

// Confirm it completed
afterWork.AwaitPassedThroughCountEqualTo(1);
```

This is the key pattern for testing blocking behavior deterministically:
- `beforeWork` gate proves the thread **entered** the blocking call
- `afterWork.TryAwait...BeFalse()` proves it's **still blocking**
- After triggering the unblock, `afterWork.AwaitPassedThroughCount...` proves it **completed**

### State Properties

| Property    | Meaning                                             |
|-------------|-----------------------------------------------------|
| `Requested` | Total threads that have called `AwaitPassThrough()` |
| `Queued`    | Threads currently blocked, waiting to pass          |
| `Passed`    | Threads that have passed through                    |
| `IsOpen`    | Whether the gate is currently open                  |

`Requested == Queued + Passed` holds unless a call was cancelled or timed out: such a thread leaves the queue without passing.

### Awaiting State

You can await any condition of the gate using TryAwait or Await manually:
```csharp
gate.TryAwait(it => it.Passed > 2, WaitTimeout.Seconds(1)).Must().BeTrue(); //All TryAwait* methods Returns false on failure
gate.Await(it => it.Passed > 2, timeout: WaitTimeout.Seconds(1)); //All Await* methods throw on failure
```

For all the common needs there are predefined convenience methods
```csharp
gate.AwaitQueueLengthEqualTo(5);
gate.AwaitPassedThroughCountEqualTo(3);

gate.TryAwaitQueueLengthEqualTo(5, WaitTimeout.Milliseconds(50)).Must().BeTrue();
gate.TryAwaitPassedThroughCountEqualTo(3, WaitTimeout.Milliseconds(50)).Must().BeTrue();
```

### Async Tests and Async Code Under Test

Every wait has an `…Async` counterpart that holds no thread while it waits. Use them in async tests: a synchronous wait parks the
test's thread-pool thread for as long as it waits, a thread the code under test may need to run on, and on a machine with few
processors a handful of such waits starve the pool.

```csharp
[XF] public async Task the_handler_runs_once_the_gate_opens()
{
   await gate.AwaitQueueLengthEqualToAsync(1);
   gate.Open();
   await gate.AwaitPassedThroughCountEqualToAsync(1);
}
```

Async code under test passes through a gate with `AwaitPassThroughAsync()`, which holds no thread while the gate keeps it waiting:

```csharp
handlers.ForTommand(async (MyTommand _) => await gate.AwaitPassThroughAsync());
```

Sync and async passes queue at the same gate, are counted the same way, and are let through by the same `Open` and
`AwaitLetOneThreadPassThrough`. The post-pass-through action runs in the caller's execution context, so an ambient transaction that
flows across awaits is the caller's there too. When a wait times out, its exception names the condition, the gate's state and the
thread pool's state, so a timeout caused by a starved pool says so.

### Post-Pass-Through Actions

Inject behavior that runs immediately after a thread passes through the gate — inside the gate's lock, so it's guaranteed to execute before the next thread passes:

```csharp
// Throw an exception in the handler
gate.ThrowPostPassThrough(new IntentionalException());

// Custom action with access to the ThreadSnapshot
gate.SetPostPassThroughAction(snapshot => Log($"Isolation level: {snapshot.Transaction?.IsolationLevel}"));

// Fail the current transaction when it prepares to commit (for testing exactly-once delivery)
gate.SetPostPassThroughAction(_ => Transaction.Current!.EnlistVolatile(new FailsOnPrepare(), EnlistmentOptions.None));
```

The last one uses `System.Transactions`, and this class of yours:

```csharp
class FailsOnPrepare : IEnlistmentNotification
{
   public void Prepare(PreparingEnlistment preparingEnlistment) => preparingEnlistment.ForceRollback(new Exception("deliberate failure"));
   public void Commit(Enlistment enlistment) => enlistment.Done();
   public void Rollback(Enlistment enlistment) => enlistment.Done();
   public void InDoubt(Enlistment enlistment) => enlistment.Done();
}
```

The `ThreadSnapshot` is taken when the thread arrives at the gate, before it waits for the gate to open. Its `Transaction` is null if:

- there was no ambient transaction
- the ambient `TransactionScope` had completed, even if its transaction was still active
- the transaction was disposed

### ExecuteWithExclusiveLockWhen

Run an action while holding the gate's internal lock, but only when a condition is met. Useful for atomically inspecting and modifying gate state:

```csharp
gate.ExecuteWithExclusiveLockWhen(
   condition: it => it.Queued == 3,
   action: () => { /* runs with exclusive access to gate state */ }
);
```

## GatedCodeSection

Pairs an entrance gate and an exit gate around a block of code. Lets you control and observe both entry and exit independently.

```csharp
var section = IGatedCodeSection.NewClosed(WaitTimeout.Seconds(5), "mySection");

// Threads pass through the section by calling Execute()
runner.Start(() => section.Execute(() => DoWork()));
```

Since both gates start closed, the thread blocks at the entrance. You then control the flow:

```csharp
// Let one thread enter, observe it reach the exit gate
section.LetOneThreadEnterAndReachExit();

// The thread has run DoWork(), and is now blocked at the exit gate
section.EntranceGate.Passed.Must().Be(1);
section.ExitGate.Queued.Must().Be(1);

// Let it exit
section.ExitGate.AwaitLetOneThreadPassThrough();
```

### Shared Lock and ExecuteWithExclusiveLock

Both gates in a `GatedCodeSection` share a single underlying monitor. `ExecuteWithExclusiveLock` lets you atomically inspect or mutate state across both gates:

```csharp
// Atomically read state from both gates
var snapshot = section.ExecuteWithExclusiveLock(it => (it.EntranceGate.Passed, it.ExitGate.Queued));

// Atomically open both gates
section.ExecuteWithExclusiveLock(it =>
{
   it.EntranceGate.Open();
   it.ExitGate.Open();
});
```

> **WARNING:** Awaiting operations (`AwaitLetOneThreadPassThrough`, `AwaitQueueLengthEqualTo`, etc.) release the lock while waiting — just like `Monitor.Wait`. This means `ExecuteWithExclusiveLock` does **not** provide exclusivity across awaiting calls. Use it for atomic reads and non-blocking mutations, not for wrapping operations that block waiting for threads to pass.

Or open both gates for transparent instrumentation:

```csharp
var section = IGatedCodeSection.NewOpen(WaitTimeout.Seconds(5), "observe");

runner.Start(() => section.Execute(() => DoWork()));

// Wait for the thread to enter, then exit
section.EntranceGate.AwaitPassedThroughCountEqualTo(1);
section.ExitGate.AwaitPassedThroughCountEqualTo(1);
```

## TestingTaskRunner

Runs the actors of a test and ensures they all complete successfully within a timeout. On dispose it rethrows the exception of the
actor that failed, or throws an `AggregateException` of all their exceptions if several failed, or a `TimeoutException` if they don't all
complete in time.
A synchronous action runs on a dedicated thread, since it typically blocks, at a gate or in the code under test, and a blocked
thread-pool thread is one the code under test can't run on. An async function runs on the thread pool, since it holds no thread while
it awaits.

```csharp
using var runner = TestingTaskRunner.Create(TimeSpan.FromSeconds(10));

runner.Start(() => DoWork());
runner.Start(
   () => DoFirstThing(),
   () => DoSecondThing()
);
runner.Start(async () => await DoSomethingAsync());

// RunAsync returns the actor's task, for a test that awaits that actor itself.
await runner.RunAsync(() => DoWork()).WaitAsync(TimeSpan.FromSeconds(5));

// On Dispose: waits for every actor to complete within the timeout, and throws if any failed or didn't complete
```

## ExhaustedThreadPool

Proves that a synchronous call needs no thread-pool thread.

A synchronous method that waits for async work can finish only if the thread pool has a thread free to run that work. Usually it
has, so nothing shows. Under load it hasn't, and the call stalls, now and then, where no test sees it. `ExhaustedThreadPool.Run` makes
such a call fail every time: it occupies every worker thread of the pool, keeps the pool from adding any, and runs the call on a
thread of its own. A call that finishes then needed no thread-pool thread.

```csharp
ExhaustedThreadPool.Run(() => store.Get(id)); // Throws a TimeoutException if Get waits for a thread-pool thread
```

It returns what the call returned, and throws what the call threw. A call that returns a task is refused with an `ArgumentException`,
since its finishing would prove nothing of the task's work.

### Tests that use it must not run in parallel with others

> **WARNING:** It exhausts the thread pool of **the whole process**. Every other test in the process that needs the pool stalls
> meanwhile, and may time out.

In xUnit, put the tests that use it in a collection whose definition disables parallelization. xUnit then runs them one at a time,
while no other test of the project runs:

```csharp
[CollectionDefinition(nameof(ExhaustsTheThreadPool), DisableParallelization = true)]
public class ExhaustsTheThreadPool;

[Collection(nameof(ExhaustsTheThreadPool))]
public class The_store
{
   [Fact] public void gets_a_value_without_a_thread_pool_thread() => ExhaustedThreadPool.Run(() => _store.Get(_id));
}
```

`[Collection]` without that definition isn't enough: it only keeps the collection's own tests from running in parallel with each other.

Only one run can be in progress in the process at a time. Another throws an `InvalidOperationException` at once, and leaves the one in
progress unharmed.

### When a call is late

A call gets 10 seconds, or the `timeout` you give it. If it is late, the pool stays exhausted for as long again, and once the pool is
released, the call gets as long a last time. The `TimeoutException` says which of these it was:

- **It most likely needs a thread-pool thread:** it finished only once the pool was released.
- **It is slow, but needs no thread-pool thread:** it finished with the pool still exhausted. Give it a longer timeout.
- **It hasn't finished,** although the pool was released. It is left running, on a background thread.

If the call finished by throwing, its exception is the inner exception.

To find out where a late call waits, pass `diagnoseLateCall`. It collects evidence, such as a dump of the process, while the call is
stuck:

```csharp
ExhaustedThreadPool.Run(() => store.Get(id), diagnoseLateCall: thread =>
{
   var dump = WriteDumpOfThisProcess();                      // The pool is still exhausted
   return () => StackOfThread(thread.ManagedThreadId, dump); // The pool is released
});
```

- **Your function gets the call's thread, and runs while the pool is still exhausted.** It must need no thread-pool thread itself: it
  would wait for it forever.
- **The function it returns runs once the pool is released,** so that one may need the pool. The text it returns becomes part of the
  exception's message. Reading a dump belongs here: Microsoft.Diagnostics.Runtime waits for a thread-pool thread when it reads a dump's
  threads on Windows.

### In async tests

`Run` blocks the thread that calls it until the call has finished. After an `await` of socket I/O, an async test can resume on the
very thread that handles the sockets' events. If the call then waits for a reply on a socket, the thread that must receive the reply is
the one `Run` blocks, and the call never finishes, though it needs no thread-pool thread. Start the run on a thread-pool thread
instead, which then counts as one of the occupied ones:

```csharp
await Task.Run(() => ExhaustedThreadPool.Run(() => connection.Query(sql)));
```

## Putting It All Together

A realistic example testing that a blocking method does not return until explicitly unblocked:

```csharp
[XF] public void Wait_does_not_return_until_the_signal_is_set()
{
   using var signal = new ManualResetEventSlim();
   var beforeAwaitingGate = IThreadGate.NewOpen(WaitTimeout.Seconds(5));
   var afterAwaitingGate  = IThreadGate.NewOpen(WaitTimeout.Seconds(5));

   _runner.Start(() =>
   {
      beforeAwaitingGate.AwaitPassThrough();     // instrumentation: "I'm about to block"
      signal.Wait();                             // the blocking call under test
      afterAwaitingGate.AwaitPassThrough();      // instrumentation: "I've unblocked"
   });

   // 1. Confirm the thread has entered Wait
   beforeAwaitingGate.AwaitPassedThroughCountEqualTo(1);

   // 2. Prove Wait is still blocking
   afterAwaitingGate.TryAwaitPassedThroughCountEqualTo(1, WaitTimeout.Milliseconds(50))
                    .Must().BeFalse();

   // 3. Trigger the unblock
   signal.Set();

   // 4. Confirm Wait returned
   afterAwaitingGate.AwaitPassedThroughCountEqualTo(1);
}
```

## Installation

```shell
dotnet add package Compze.Threading.Testing
```

## License

[Apache 2.0](https://github.com/mlidbom/Compze.Threading/blob/main/LICENSE.txt)
