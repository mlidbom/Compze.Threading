# Changelog

All notable changes to Compze.Threading will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.33.0

**Breaking changes.** If you use Compze.Threading.Interprocess, upgrade it to 0.34.0-alpha alongside this package.

- **The assertion exceptions that the package throws are the types of Compze.Internals.Contracts now,** in the namespace
  `Compze.Internals.Contracts.Exceptions`, and no longer those of Compze.Contracts. A specification that names an old type
  fails, and a `catch` that names one catches nothing. Name the .NET exception that the type derives from instead:

| Thrown | Name instead |
|---|---|
| `StateAssertionFailedException`, such as when a thread that holds a monitor starts an async condition wait on it | `InvalidOperationException` |
| `ArgumentAssertionFailedException`, such as for an infinite `LockTimeout` | `ArgumentException` |

- **The package no longer brings in Compze.Contracts,** but Compze.Internals.Contracts 0.9.0 in its place. Code that uses
  Compze.Contracts without referencing it no longer compiles: reference Compze.Contracts 0.8.0, or move to
  Compze.Internals.Contracts.
- **Documented:** when a condition wait times out, in the remarks of `IAwaitableCriticalSection` and its `TryAwaitAsync`. The
  behavior is that of 0.32.1.

## 0.32.1

- **Fixed:** a condition wait of `IAwaitableMonitor` or `IAwaitableThreadShared`, synchronous or async, could time out
  without evaluating its condition after its timeout expired: when the timeout expired while the wait evaluated the
  condition and found it false. On a supplied `TimeProvider`, a wait whose condition held once the clock reached the
  timeout could then return false. A wait now times out only once it has found its condition false at an evaluation that
  began after its timeout expired.
- If you use Compze.Threading.Interprocess, upgrade it to 0.33.2-alpha alongside this package.

## 0.32.0

**Breaking changes. Rebuild every assembly that calls `ConfigureAwaitBX.caf`.** The call syntax stays the same,
but the compiled call refers to its return type. Upgrade dependencies that call it to builds compiled against
0.32.0. If you use Compze.Threading.Interprocess or Compze.Threading.Testing, upgrade them alongside this
package to 0.33.0-alpha or 0.30.0-alpha respectively.

- If you use Compze.Must, upgrade it to 0.21.0 or later before upgrading Compze.Threading.
  With Compze.Must 0.20.0, `MustActions.ThrowAsync` fails at run time with a `System.TypeLoadException`.
- Replace `IAwaitableMonitor.WithDefaultTimeout()` with `IAwaitableMonitor.New()`. Both use the same defaults.
- Catch `Exceptions.LockTimeoutException` in place of `Exceptions.TakeLockTimeoutException` when taking a lock
  times out. For a condition wait, replace `Exceptions.AwaitingConditionTimeoutException` with
  `Exceptions.ConditionWaitTimeoutException`.
- `Threading.ILockInternals` is no longer public. Remove casts to it and calls to
  `ILockInternals.SetTimeToWaitForStackTrace`. Its replacement, `ILockInternals.SetStackTraceFetchTimeout`,
  is internal. Timeout exceptions still report the holder's disposal stack trace when available.

If you refer to the return types of `ConfigureAwaitBX.caf` or its async enumerator explicitly, update them as follows.

| Before | Now |
|---|---|
| `Tasks.TaskAwaitableResumingOnTheThreadPool` | `Tasks.ThreadPoolResumingTaskAwaitable` |
| `Tasks.TaskAwaitableResumingOnTheThreadPool<TResult>` | `Tasks.ThreadPoolResumingTaskAwaitable<TResult>` |
| `Tasks.ValueTaskAwaitableResumingOnTheThreadPool` | `Tasks.ThreadPoolResumingValueTaskAwaitable` |
| `Tasks.ValueTaskAwaitableResumingOnTheThreadPool<TResult>` | `Tasks.ThreadPoolResumingValueTaskAwaitable<TResult>` |
| `Tasks.AsyncDisposableResumingOnTheThreadPool` | `Tasks.ThreadPoolResumingAsyncDisposable` |
| `Tasks.AsyncEnumerableResumingOnTheThreadPool<T>` | `Tasks.ThreadPoolResumingAsyncEnumerable<T>` |
| `Tasks.AsyncEnumeratorResumingOnTheThreadPool<T>` | `Tasks.ThreadPoolResumingAsyncEnumerator<T>` |

## 0.31.0

- `IAwaitableCriticalSection.Await` and `IAwaitableCriticalSection.AwaitAsync` wait for a condition and throw
  `Exceptions.AwaitingConditionTimeoutException` if the wait times out. They accept the same cancellation token and
  timeout overrides as `IAwaitableCriticalSection.TryAwait` and `IAwaitableCriticalSection.TryAwaitAsync`.
- If you use Compze.Threading.Interprocess, upgrade it to 0.31.0-alpha alongside Compze.Threading 0.31.0.

## 0.30.0

- `IAwaitableMonitor.New` and `IAwaitableThreadShared.New` have overloads taking a `TimeProvider`. Advancing a test clock
  releases synchronous and asynchronous condition waits at their timeout, including after updates that leave the condition
  false. Taking and restoring locks still use real time so a stalled clock cannot hide a deadlock.

## 0.29.0

- **Breaking: its bux classes are marked BX, not CE:** BX marks a bux, our word for beautifying, simplifying extensions for
  another library. `LazyCE<TValue>` is `LazyBX<TValue>`: replace `LazyCE` with `LazyBX` where you name it. The classes that hold
  `caf()`, `Task.RunOnThreadPoolAsync`, `Task.RunOnDedicatedThreadAsync`, `TryWaitAsync` and `ThreadPool.DescribeState` are
  `ConfigureAwaitBX`, `TaskRunBX`, `TaskWaitBX` and `ThreadPoolBX`: code that calls those members compiles unchanged, but code
  compiled against 0.28.0 must be rebuilt.
- **Requires a newer minor version of Compze.Underscore:** 0.8.0 (was 0.7.0), built against Compze.Unit 0.8.0, whose `Unit` is
  in the root namespace `Compze` (was `Compze.SystemCE`). Upgrading to this version upgrades both, so their changelogs apply
  to this upgrade as well. If you also use Compze.Threading.Interprocess, upgrade it to 0.29.0-alpha for its exact dependency on
  Compze.Threading 0.29.0.

## 0.28.0

- The Compze.Threading API is settled. This release drops the pre-release marker. Until 1.0, a minor version may still introduce a breaking API change.
- Requires Compze.Underscore 0.7.0 or later.
- Compze.Threading.Interprocess and Compze.Threading.Testing now release independently. If you also use Interprocess, upgrade it to 0.28.0-alpha for its exact dependency on Compze.Threading 0.28.0.

## 0.27.0-alpha

- **Breaking: `LazyCE<TValue>`'s `IsInitialized` is now `IsValueCreated`, and its `ValueIfInitialized()` is now `ValueIfCreated()`,** the words .NET's `Lazy<T>` uses, so a consumer who knows `Lazy<T>` finds them where they look. Nothing else changes: replace `.IsInitialized` with `.IsValueCreated` and `.ValueIfInitialized()` with `.ValueIfCreated()` where you read a `LazyCE`.

## 0.26.1-alpha

- **Released with Compze.Threading.Interprocess's fix, at the family's one version:** nothing changed in Compze.Threading.

## 0.26.0-alpha

- **New: `Task.RunOnThreadPoolAsync(work)`, which runs work on a thread-pool thread, never on the caller's thread,** in `Compze.Threading.Tasks`: a static member of `Task`, written as `Task.Run` is. `Task.Run` runs the work on the caller's thread when a thread-pool thread starts it and at once waits for it synchronously, by `Wait()`, `Result`, `GetAwaiter().GetResult()` or `Task.WaitAll`: task inlining. For work, work with a result, async work and async work with a result; the task of async work completes as the whole async work does, with every exception, or canceled. It was `TaskCE.RunAsync` in Compze.Internals.SystemCE, which no longer has it: replace `TaskCE.RunAsync(` with `Task.RunOnThreadPoolAsync(`. Its task no longer runs its continuations asynchronously: the code after an await of it may run on the thread-pool thread that ran the work.
- **New: `Task.RunOnDedicatedThreadAsync(blockingWork)`, which runs blocking work on a thread of its own,** in `Compze.Threading.Tasks`, so that it holds no thread-pool thread while it blocks. The code after an await of its task never runs on that thread, and async work is refused at compile time. It was `TaskCE.RunOnDedicatedThreadAsync` in Compze.Internals.SystemCE, which no longer has it: replace `TaskCE.RunOnDedicatedThreadAsync(` with `Task.RunOnDedicatedThreadAsync(`.
- **New: `ThreadPool.DescribeState()`, the thread pool's state in one line,** in `Compze.Threading`, for the message of a wait that timed out. It was `ThreadPoolCE.DescribeState()` in Compze.Internals.SystemCE, which no longer has it.

## 0.25.0-alpha

- **New: `task.TryWaitAsync(waitTimeout)`, a wait of at most a `WaitTimeout` that returns whether the task finished,** in `Compze.Threading.Tasks`: `if(!await exited.TryWaitAsync(WaitTimeout.Seconds(2))) Abort();`. It holds no thread while it waits, throws nothing for a timeout, and leaves nothing running once it returns, where the BCL's `task.WaitAsync(timeout)` throws a `TimeoutException`, and a race with a delay, `await Task.WhenAny(task, Task.Delay(timeout))`, leaves the delay's timer running, which the .NET SDK's warning CA2027 points out. A task that failed or was canceled has finished: it returns true, and you await the task to see how. Its `CancellationToken` ends the wait with an `OperationCanceledException`, as it ends the condition waits', unless the task has finished. For a `Task<TResult>` too.

## 0.24.1-alpha

- **The package's suppressor of the undisposed-object warning, CA2000, also suppresses it for an object awaited through `caf()` that a `using` disposes,** as `using var pipe = await OpenedAsync().caf();`, a `using` statement that declares it or takes it as its resource, and the `await using` form of each. CA2000 gave that warning through `caf()`, and not through the BCL's `ConfigureAwait(false)`. The `#pragma warning disable CA2000` you wrote for it can go.

## 0.24.0-alpha

- **`caf()` for `await foreach`:** `await foreach(var item in source.caf())` for an `IAsyncEnumerable<T>`, and `source.WithCancellation(token).caf()` with a cancellation token, in place of the BCL's `ConfigureAwait(false)`. Each step of the loop, and the code after it, which awaits the disposal of its enumerator, resumes on the thread pool without capturing the `SynchronizationContext`, also when a thread outside the pool completes the step: what `caf()` already does for every other await. Structs, which the compiler finds by their members, so a step costs what `caf()` costs an await of a `ValueTask<bool>`, and nothing more. The types: `AsyncEnumerableResumingOnTheThreadPool<T>` and its enumerator, `AsyncEnumeratorResumingOnTheThreadPool<T>`, in `Compze.Threading.Tasks`.

## 0.23.0-alpha

- **Released with Compze.Threading.Interprocess's change, at the family's one version:** nothing changed in Compze.Threading.

## 0.22.0-alpha

- **The package suppresses the .NET SDK's undisposed-object warning, CA2000, where `caf()` passes the object on,** as CA2000 doesn't warn for the BCL's `ConfigureAwait(false)`: for an object that the next statement disposes by `await using` through `caf()`, as `var it = new X();` followed by `await using var _ = it.caf();`, for an object awaited through `caf()` that its method returns, and for one awaited through `caf()` that its method stores in a field or property. Every other CA2000 warning stands. The `#pragma warning disable CA2000` you wrote for those can go. A suppressor in the package's `analyzers/dotnet/cs`, which your compiler loads with the package: nothing to install.

## 0.21.0-alpha

- **Released with Compze.Threading.Testing's change, at the family's one version:** nothing changed in Compze.Threading.

## 0.20.1-alpha

- **Released with Compze.Threading.Interprocess's fix, at the family's one version:** nothing changed in Compze.Threading.

## 0.20.0-alpha

- **Released with Compze.Threading.Interprocess's change, at the family's one version:** nothing changed in Compze.Threading.

## 0.19.0-alpha

- **Released from its own repository now, [mlidbom/Compze.Utilities](https://github.com/mlidbom/Compze.Utilities),** where it moved from Compze's with its history, with Compze.Threading, Compze.Threading.Interprocess and Compze.Threading.Testing: the release family Compze.Threading, which releases together at one version.
- **Its version jumps from 0.17.0-alpha to 0.19.0-alpha,** the family's version: Compze.Threading.Interprocess was released at 0.18.0-alpha. Nothing else changes for you.
- **Requires newer patch versions of other Compze packages:** Compze.Contracts 0.7.3 (was 0.7.2), Compze.Underscore 0.6.1-beta (was 0.6.0-beta). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.17.0-alpha

- **`caf()` is public here, in the namespace `Compze.Threading.Tasks`,** moved from Compze.Internals.SystemCE: `task.caf()` in place of `task.ConfigureAwait(false)`, for a `Task`, a `Task<TResult>`, a `ValueTask`, a `ValueTask<TResult>` and, for `await using`, an `IAsyncDisposable`, and `caf(ConfigureAwaitOptions)` for a `Task`. The await doesn't capture the `SynchronizationContext`, and the code after it resumes on the thread pool, also when a thread outside the pool completes the task. `ConfigureAwaitCE`'s documentation says why, and what it costs an await. Code that took `caf()` from Compze.Internals.SystemCE needs `using Compze.Threading.Tasks;`.

## 0.16.3-alpha

- **A cancelled synchronous `IAwaitableMonitor` condition wait no longer, now and then, waits on until its wait timeout, which is infinite by default.** On .NET 11, it observed its cancellation token through `ManualResetEventSlim`, which misses a cancellation that comes just as it begins to wait.
- **A `RunOnce.RunIfFirstCall` caller that waits for the first call no longer, now and then, misses its cancellation and waits until that call finishes,** for the same reason.

## 0.16.2-alpha

- Cancelling or interrupting a synchronous `IAwaitableMonitor` condition wait lets a caller that entered without locks leave while another thread still holds the monitor. A caller that entered with locks regains exactly those levels before observing cancellation. If restoration times out or is interrupted, the caller has lost its locks and can safely unwind its old scopes.

## 0.16.1-alpha

- Removed the unused internal `LockDisposer` type. The public API is unchanged.

## 0.16.0-alpha

- **Breaking:** `RunOnce.RunIfFirstCall` takes an optional cancellation token. A subsequent caller can abandon its wait while the first caller retains responsibility for the action.
- **Breaking for code that shares a value type.** `IShared<TShared>`, `IThreadShared<TShared>`, `IAwaitableShared<TShared>`, `IAwaitableThreadShared<TShared>` and their `New` factories now require `where TShared : class`. The same constraint applies to `IProcessShared<TShared>` and `IAwaitableProcessShared<TShared>` in Compze.Threading.Interprocess. To share a counter, put it on a class and update its field or property under the lock.

## 0.15.0-alpha

- **`TaskAwaitableResumingOnTheThreadPool` and its siblings move here from Compze.Internals.SystemCE, in the new namespace `Compze.Threading.Tasks`:** the awaitables that Compze.Internals.SystemCE's `caf()` returns for a `Task`, a `Task<TResult>`, a `ValueTask`, a `ValueTask<TResult>` and an `IAsyncDisposable`, so that the code after an await resumes on the thread pool. A task already completed goes on synchronously, and otherwise the code after the await runs inline if a thread-pool thread completes the task, and is queued to the thread pool if another thread does.
- **An async condition wait that a thread outside the thread pool cancels goes on on the thread pool,** in `IAwaitableMonitor`'s `TryAwaitAsync` and `TryUpdateWhenAsync`, and so in `ReadWhenAsync` and `UpdateWhenAsync`. Cancelling runs the token's callbacks inside `CancellationTokenSource.Cancel()`, and until now the wait went on there: before `Cancel()` returned, the cancelling thread took the lock, evaluated the condition once more, and ran the code of a caller that awaited the wait through `ConfigureAwait(false)`. Compze.Threading's own awaits now all resume on the thread pool, through these awaitables.
- **Breaking: `RunOnceAsync` is removed,** which no code used. Its public `IsFirstCall()` took the first call without running the action, so a `RunIfFirstCallAsync` after it waited for good. To run an async action once and have every caller await that one run, keep the task its first call starts: `new LazyCE<Task>(() => RunAsync())`, whose `Value` each caller awaits.
- **Breaking: `CriticalSectionDoubleCheckedLocking` and `AwaitableCriticalSectionDoubleCheckedLocking` are removed,** the `DoubleCheckedLocking` extensions of `ICriticalSection` and `IAwaitableCriticalSection`. `LazyCE<TValue>`, `Lazy<T>` and `LazyInitializer` create a value once, the first time it is read, without taking a lock afterwards. Code that needs no lock-free read creates the value under the lock: `monitor.Locked(() => _value ??= Create())`.

## 0.14.1-alpha

- **`IAwaitableShared`'s synchronous members mark their delegates `[InstantHandle]`,** as `IShared.Locked` does: they run only during the call, so ReSharper no longer warns that one captures what the caller disposes after the call. Nothing else changes.

## 0.14.0-alpha

- **A condition wait's `WaitTimeout` is timed by `Stopwatch`, not by the system clock,** in `IAwaitableMonitor`'s synchronous and async waits alike: setting the clock, or its adjusting itself, no longer shortens or lengthens a wait.
- **`WaitTimeout.Zero`:** a wait timeout of no time at all, for a wait that answers at once instead of waiting, as `LockTimeout.Zero` is for taking a lock. Compze.Threading.Interprocess's `IProcessLock.TryTake(purpose, WaitTimeout.Zero)` uses it.

## 0.13.0-alpha

- **`LazyCE<TValue>` moves here from Compze.Internals.SystemCE,** in the namespace `Compze.Threading`, so that applications can use it from a package meant to be referenced: a value its factory creates the first time it is read, which improves on `Lazy<T>` where `Lazy<T>` gets in the way. A factory that throws runs again on the next read instead of its exception being cached for good, a deadlock between factories throws after `LockTimeout.Default` instead of hanging, and an instance is one 32-byte object. It moves as it was, and then changes as the next entry says: see Compze.Internals.SystemCE's changelog, up to 0.5.0-internal, for its earlier history. The README has a section on it.
- **`LazyCE<TValue>` can hold a null value, and lets go of its factory once the value is created.** `TValue` may be a nullable reference type (`where TValue : class?`), and a factory that creates null runs once, as for any other value: before, a null value meant no value yet, so such a factory ran again on every read. The new `IsInitialized` tells a value created null from one not yet created, which `ValueIfInitialized()` can't. An instance is still one 32-byte object: it holds its factory until the value is created and no longer, and that is how it knows the value is created, so from then on the factory, and whatever it captured, can be collected. Creating an instance and reading its value takes as long as before, about 17 ns, and a later read under a nanosecond. A null factory throws an `ArgumentException` when the instance is created, instead of a `NullReferenceException` at the first read.

## 0.12.0-alpha

- **Targets .NET 11 (`net11.0`) instead of .NET 10, and is compiled with runtime async:** the runtime, instead of state machines the compiler generates, suspends and resumes its async methods, so live stack traces show the real call chain. An application that uses this version must target .NET 11.
- **`TryUpdateWhen` can return what the update returns:** `IAwaitableCriticalSection.TryUpdateWhen(condition, func, out result, …)` and `IAwaitableShared<T>.TryUpdateWhen(condition, update, out result, …)`, the update counterparts of `TryReadWhen`. Both are default interface methods, so code that implements either interface needs no change.
- **The documentation says why reads and updates are declared apart, and what that asks of the code.** The declaration tells whoever reads the code whether the state changes there, and only releasing an update lock wakes the waits for a condition, since only an update can make a condition true. So code under a read lock must not change the state, and neither may a condition: a change there wakes no wait. All locks are exclusive, read locks included. And a wait for a condition waits forever by default: the deadlock diagnosis covers taking a lock.
- The README's examples that didn't compile are fixed: one called `IAwaitableThreadShared.WithDefaultTimeouts`, which doesn't exist (it is `New`), and others named a variable `lock`.

## 0.11.0-alpha

- **Async condition waits, which hold no thread while they wait.** `IAwaitableCriticalSection` gains `TryAwaitAsync` and `TryUpdateWhenAsync`, and the default interface methods `ReadWhenAsync` and `UpdateWhenAsync` (with an action, or with a func whose result it returns). While the condition is false nothing waits but a task, which the next update-lock release completes, so no thread is parked. A synchronous condition wait on a thread-pool thread holds that thread for as long as it waits, and enough of them starve the pool: the work they wait for can't get a thread to run on. Taking the lock stays synchronous and brief, and the condition and the action or func run under the lock, on whichever thread resumes the wait. `IAwaitableMonitor` implements them, and so does `IAwaitableMutex` from Compze.Threading.Interprocess 0.6.0-alpha.
- **`IAwaitableShared<T>` gains the same async condition waits:** `ReadWhenAsync`, `UpdateWhenAsync`, `TryUpdateWhenAsync` and `TryAwaitAsync`, with the default interface methods `UpdateWhenAsync` (with an action) and `AwaitAsync`. `IAwaitableThreadShared<T>` implements them on its monitor. Breaking only for code that implements `IAwaitableShared<T>` itself: the four are new abstract members.
- **A thread that holds the critical section can't start an async condition wait on it.** A synchronous wait releases its caller's lock while it waits and takes it back before it returns; an async wait may resume on another thread, which can do neither. So it fails at once with a `StateAssertionFailedException`, instead of waiting until its timeout for an update its own caller's lock prevents.
- Breaking only for code that implements `IAwaitableCriticalSection` itself: `TryAwaitAsync` and `TryUpdateWhenAsync` are new abstract members.
- A monitor, as `IMonitor.New` and `IAwaitableMonitor.New` create it, is 152 bytes instead of 144: the field the async waits need. What it holds is created only when an async wait waits.
- The internal `TryAwaitOnDedicatedThreadAsync`, which parked a dedicated thread for each waiting async caller, is gone, and Compze.Tessaging no longer sees this package's internals.

## 0.10.1-alpha

- A monitor, as `IMonitor.New` and `IAwaitableMonitor.New` create it, is four allocations and 144 bytes instead of nine and 384, so code can create one for each of a great many objects. The objects that release its lock call the monitor directly instead of through a delegate each, it locks on the object wrapping the .NET `Monitor` instead of on a separate object, it needs no lock to record lock timeouts, and its list of them starts out as the shared empty one. Taking and releasing a lock still allocates nothing.
- Fixed: when taking a monitor's lock timed out, the exception's message named the monitor's default timeout, even when the call had passed a timeout of its own.

## 0.10.0-alpha

- **Breaking:** `DoubleCheckedLocking` with `tryRead` gives its functions the field's value: `tryRead` is a `Func<TField, TResult?>` and `createUpdatedFieldValue` a `Func<TField, TField>`. `tryRead` gets the value read with acquire semantics, paired with the release that publishes an updated value (`Volatile.Write`, which replaces `Interlocked.Exchange`), so `createUpdatedFieldValue` may change other state too, and the warning against that is gone, as it went from the single-field overloads in 0.9.1-alpha. When `tryRead` finds nothing in the updated value, the call throws an `ArgumentException` instead of an `Exception`.
- `DoubleCheckedLocking`: a value creation that reads the value it is creating, directly or not, makes the call throw an `InsufficientExecutionStackException` when the stack is nearly used up. Every critical section lets the thread holding its lock enter it again, so the creation ran again and again until the stack overflowed, which ends the process. A check whether the thread already holds the lock can't replace this: creating another field guarded by the same critical section is legitimate.

## 0.9.1-alpha

- Fixed a deadlock in the condition waits of `IAwaitableCriticalSection` as implemented by `IAwaitableMonitor` (`TakeReadLockWhen`, `TakeUpdateLockWhen`, their `Try` forms, and the waits built on them) when given a cancellable token. A cancellation that landed while the waiting thread held the lock, such as while it evaluated its condition, deadlocked the waiting thread and the cancelling one permanently: the wait disposed its cancellation registration, which waits for a running callback, and the callback waited for the lock. The wait now unregisters the callback instead of waiting for it.
- `DoubleCheckedLocking` on a single field no longer forbids its factory to change state other than the value it creates. A thread that got the value without taking the lock could see that other state as it was before the factory ran. The lock-free read of the field is now an acquire, paired with the release that publishes the value (`Volatile.Read` and `Volatile.Write`, which replaces `Interlocked.Exchange`), so such a thread sees everything the factory wrote before returning it. The documentation now states the guarantees: the factory runs once, under the lock, and runs again on the next call if it throws.

## 0.9.0-alpha

- Internal async bridging for condition waits: `IAwaitableCriticalSection` gains the `_internal` extension `TryAwaitOnDedicatedThreadAsync`, awaiting the blocking `TryAwait` from async callers. The condition is first evaluated inline on the calling thread — in the common case it already holds, and awaiting must not cost a thread to discover that; only a wait that must actually block parks a thread, and the name says where: a dedicated thread, because a condition wait can span seconds and parked pool threads starve the pool. Internal deliberately: it belongs on the public surface once the API is declared ready for publishing; Tessaging's waiting sends consume it meanwhile (`InternalsVisibleTo`).
- The `IShared`/`IAwaitableShared` container interfaces are dissolved. They existed to keep an implementation out of sight, which is what the `_internal`/`_private` namespace sections do now.
- The visibility sweep reaches this package: non-public machinery moves below `_internal`/`_private` namespace sections — the markers that replaced the old `Internal`/`Private` spelling — and types and members are narrowed to the least visibility that compiles.

## 0.8.0-alpha

### Added

- **`IAwaitableCriticalSection.TryReadWhen(condition, func, out result, …)` and `IAwaitableShared<TShared>.TryReadWhen(condition, read, out result, …)`** — the read counterpart of `TryUpdateWhen`. Blocks until the condition holds or the timeout expires; on success runs the read within the read lock still held from evaluating the condition, returns its value via `out`, and returns `true`; on timeout returns `false` without reading. Unlike `TryAwait`, which releases the lock before returning, it keeps the lock held across the read, so an expensive read can be gated on a cheaply-evaluated condition.
- **`IAwaitableShared<TShared>.TryAwait(condition, cancellationToken, timeout)`** — the pure condition wait: blocks until the condition returns true for the shared object or the timeout expires, returning whether it did. Unlike `TryUpdateWhen` nothing is written when the condition passes, so waiters observing the shared object never wake each other.

## 0.7.0-alpha

### Changed

- **Moved the cross-process primitives to a new package, Compze.Threading.Interprocess.** `IMutex`, `IAwaitableMutex`, `IProcessShared`/`IAwaitableProcessShared`, the new adaptive-backoff `ISignalPollingPolicy`, and the file-based `InterprocessSignal` now live there, so the young cross-process tier can version independently of the mature in-process one. This package now holds only the in-process primitives (`IMonitor`, `IAwaitableMonitor`, `IThreadShared`, `IAwaitableThreadShared`, double-checked locking, `RunOnce`) and the shared `ICriticalSection`/`IAwaitableCriticalSection`/`IShared` abstractions that both tiers implement. Namespaces are unchanged, so cross-process consumers only add a reference to the new package.

## 0.6.0-alpha

### Fixed

- Removed spurious type parameter causing ambiguous method errors.

## 0.5.0-alpha

### Added

- **`IAwaitableMutex` — `Monitor.Wait` semantics across processes.** The full `IAwaitableCriticalSection` model (read/update locks, `TakeReadLockWhen(condition)`, `TakeUpdateLockWhen(condition)`, `TryTake*` variants) now works across process boundaries, backed by a system `Mutex` and a file-based `InterprocessSignal`. Mirrors `Monitor.Wait` exactly: releases all lock nesting levels while waiting and reacquires on signal. `Global` (cross-session) and `Local` (single-session) variants. As far as we know, no other .NET library exposes the full Monitor/condition-wait model over a cross-process mutex.
- **`IAwaitableProcessShared<T>`** — pairs a shared object with an `IAwaitableMutex` for coordinating access to external resources (files, ports, databases) across processes.
- `InterprocessSignal` and `InterprocessChangeCounter` — file-based primitives for cross-process notification. Conditions are only re-evaluated when an update lock is released, not on every poll interval.
- Cancellation token support throughout the public API.
- Abandoned-mutex recovery.

### Changed

- Renamed `IAwaitableMonitor` → `IAwaitableCriticalSection` so the abstraction reads correctly when applied to both in-process and cross-process implementations.
- Renamed `IMonitor` → `ILock` → `ICriticalSection` (final).
- Refactored the public API.
- README and full XML doc comments on every public type and method.

### Fixed

- Race conditions in awaitable mutex.
- `Thread.Interrupt` reliability on Linux (less aggressive polling).
- Default deadlock-detection stack-trace timeout.

## 0.3.0-alpha

- Major refactorings of the public interfaces
- README updates
- Project rename

## 0.2.0-alpha.1

Refactoring.

## 0.1.0-alpha.3

- Initial pre-release
