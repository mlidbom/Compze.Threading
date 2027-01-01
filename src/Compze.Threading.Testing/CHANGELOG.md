# Changelog

All notable changes to Compze.Threading.Testing will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.31.1-alpha

- **Fixed: a thread can pass an `IThreadGate` when its ambient transaction can no longer be used.** `AwaitPassThrough` and
  `AwaitPassThroughAsync` threw an `InvalidOperationException`, "The current TransactionScope is already complete.", when the ambient
  `TransactionScope` had completed, and an `ObjectDisposedException` when the transaction was disposed. Background work that was started
  in a scope inherits the scope, so a test with such work failed now and then, depending on when it reached the gate.
- **`ThreadSnapshot.Transaction` is null in these cases:**
  - there was no ambient transaction, as before
  - the ambient `TransactionScope` had completed, even if its transaction was still active
  - the transaction was disposed
- **The documentation comments of `ThreadSnapshot` state when it is taken:** when the thread arrives at the gate, before it waits for
  the gate to open. They said when it passes, which was never so. Those of `AwaitPassThrough` and `AwaitPassThroughAsync` state that
  the wait also ends with a `ConditionWaitTimeoutException`, when the gate's `WaitTimeout` expires, and that such a visitor leaves the
  queue without passing, as a cancelled one does.
- **Every example in the README compiles.** One of them used `IThreadGate.FailTransactionOnPreparePostPassThrough`, which 0.19.0-alpha
  removed.

## 0.31.0-alpha

- **Added `ExhaustedThreadPool`,** which proves that a synchronous call needs no thread-pool thread, and so hides no wait for async
  work: `ExhaustedThreadPool.Run(() => store.Get(id))` runs the call while every worker thread of the pool is occupied, and throws a
  `TimeoutException` if the call doesn't finish. It exhausts the thread pool of the whole process, so tests that use it must not
  run in parallel with others: README.md shows how to do that in xUnit.

**Breaking changes.** Requires Compze.Threading 0.33.0 or later.

- **The assertion exceptions that the package throws are the types of Compze.Internals.Contracts now,** in the namespace
  `Compze.Internals.Contracts.Exceptions`, and no longer those of Compze.Contracts. A specification that names an old type
  fails, and a `catch` that names one catches nothing. Name the .NET exception that the type derives from instead:

| Thrown | Name instead |
|---|---|
| `StateAssertionFailedException`, such as when `IGatedCodeSection.LetOneThreadPass` is called on a section that isn't empty | `InvalidOperationException` |

- **The package no longer brings in Compze.Contracts,** but Compze.Internals.Contracts 0.9.0 in its place. Code that uses
  Compze.Contracts without referencing it no longer compiles: reference Compze.Contracts 0.8.0, or move to
  Compze.Internals.Contracts.

## 0.30.0-alpha

- **Breaking change.** Replace `TestingTaskRunner.WithTimeout(timeout)` with `TestingTaskRunner.Create(timeout)`.
  The timeout still limits how long disposal waits for the actors to finish.
- Requires Compze.Threading 0.32.0 or later. Rebuild assemblies that call `ConfigureAwaitBX.caf`.
  For gate waits that time out, catch `Exceptions.ConditionWaitTimeoutException` in place of
  `Exceptions.AwaitingConditionTimeoutException`.

## 0.29.0-alpha

- **Built against Compze.Threading 0.29.0,** which marks its bux classes BX, and Compze.Underscore 0.8.0, built against
  Compze.Unit 0.8.0, whose `Unit` is in the root namespace `Compze`. Nothing changed in Compze.Threading.Testing's API, but
  code compiled against 0.28.0-alpha must be rebuilt.
- **Requires Compze.Threading 0.29.0 and Compze.Underscore 0.8.0 or later** (were 0.28.0 and 0.7.0). Their changelogs apply to
  this upgrade as well.

## 0.28.0-alpha

- Compze.Threading.Testing now releases independently and stays in alpha.
- Requires Compze.Threading 0.28.0 and Compze.Underscore 0.7.0 or later. It uses only the public API of Compze.Threading, so later compatible releases can be consumed without upgrading Compze.Threading.Testing.

## 0.27.0-alpha

- **Released with Compze.Threading's change, at the family's one version:** nothing changed in Compze.Threading.Testing.
- **Requires newer minor versions of other Compze packages:** Compze.Threading 0.27.0-alpha (was 0.26.1-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.26.1-alpha

- **Released with Compze.Threading.Interprocess's fix, at the family's one version:** nothing changed in Compze.Threading.Testing.
- **Requires newer patch versions of other Compze packages:** Compze.Threading 0.26.1-alpha (was 0.26.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.26.0-alpha

- **Released with Compze.Threading's change, at the family's one version:** nothing changed in Compze.Threading.Testing that you can see. It now runs its actors with Compze.Threading's `Task.RunOnThreadPoolAsync` and `Task.RunOnDedicatedThreadAsync`, in place of copies of its own.
- **Requires newer minor versions of other Compze packages:** Compze.Threading 0.26.0-alpha (was 0.25.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.25.0-alpha

- **Released with Compze.Threading's change, at the family's one version:** nothing changed in Compze.Threading.Testing.
- **Requires newer minor versions of other Compze packages:** Compze.Threading 0.25.0-alpha (was 0.24.1-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.24.1-alpha

- **Released with Compze.Threading's fix, at the family's one version:** nothing changed in Compze.Threading.Testing.
- **Requires newer patch versions of other Compze packages:** Compze.Threading 0.24.1-alpha (was 0.24.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.24.0-alpha

- **Released with Compze.Threading's change, at the family's one version:** nothing changed in Compze.Threading.Testing.
- **Requires newer minor versions of other Compze packages:** Compze.Threading 0.24.0-alpha (was 0.23.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.23.0-alpha

- **Released with Compze.Threading.Interprocess's change, at the family's one version:** nothing changed in Compze.Threading.Testing.
- **Requires newer minor versions of other Compze packages:** Compze.Threading 0.23.0-alpha (was 0.22.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.22.0-alpha

- **Released with Compze.Threading's change, at the family's one version:** nothing changed in Compze.Threading.Testing.
- **Requires newer minor versions of other Compze packages:** Compze.Threading 0.22.0-alpha (was 0.21.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.21.0-alpha

- **Breaking: when several actors fail, `TestingTaskRunner.Dispose` and `DisposeAsync` throw an `AggregateException` of every failed actor's exception, in the order the actors failed.** Before, they threw the first failure alone, and the other actors' failures were lost. One failed actor's exception is still rethrown as it was thrown. `DisposeAsync` now orders the failures as `Dispose` does, and when its timeout runs out it throws a `TimeoutException` saying how long it waited.
- **Requires newer minor versions of other Compze packages:** Compze.Threading 0.21.0-alpha (was 0.20.1-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.20.1-alpha

- **Released with Compze.Threading.Interprocess's fix, at the family's one version:** nothing changed in Compze.Threading.Testing.
- **Requires newer patch versions of other Compze packages:** Compze.Threading 0.20.1-alpha (was 0.20.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.20.0-alpha

- **Released with Compze.Threading.Interprocess's change, at the family's one version:** nothing changed in Compze.Threading.Testing.
- **Requires newer minor versions of other Compze packages:** Compze.Threading 0.20.0-alpha (was 0.19.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.19.0-alpha

- **Released from its own repository now, [mlidbom/Compze.Utilities](https://github.com/mlidbom/Compze.Utilities),** where it moved from Compze's with its history, with Compze.Threading, Compze.Threading.Interprocess and Compze.Threading.Testing: the release family Compze.Threading, which releases together at one version.
- **Breaking: `IThreadGate.FailTransactionOnPreparePostPassThrough` is gone.** To upgrade, write `gate.SetPostPassThroughAction(_ => <fail the ambient transaction on prepare>)`: enlist in `Transaction.Current`, with `EnlistVolatile`, a resource manager whose `Prepare` calls `ForceRollback(exception)` on the enlistment it is given.
- **Its gates no longer log each call's entry and exit,** and it no longer depends on Compze.Internals.Logging or Compze.Internals.SystemCE.
- **Requires newer minor versions of other Compze packages:** Compze.Threading 0.19.0-alpha (was 0.17.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.
- **Requires newer patch versions of other Compze packages:** Compze.Contracts 0.7.3 (was 0.7.2), Compze.Underscore 0.6.1-beta (was 0.6.0-beta). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.9.2-alpha

- **Awaits through `caf()` from Compze.Threading,** where it moved from Compze.Internals.SystemCE. Code of yours that calls `caf()` needs `using Compze.Threading.Tasks;` once this upgrade brings the new Compze.Internals.SystemCE. Nothing else changed.
- **Requires newer minor versions of other Compze packages:** Compze.Internals.SystemCE 0.19.0-internal (was 0.18.2-internal), Compze.Threading 0.17.0-alpha (was 0.16.2-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.9.1-alpha

- Synchronous `TestingTaskRunner.Dispose` observes completed actors and enforces its timeout while every thread-pool worker is occupied. Dedicated actors can finish and their failures still reach the caller.

## 0.9.0-alpha

- **Breaking:** Gate condition waits, single-pass controls, gated executions and exclusive section access accept cancellation tokens. A cancelled visitor leaves the queue without counting as passed. The parameterless visitor methods remain available as callbacks.
- **Requires newer minor versions of other Compze packages:** Compze.Internals.SystemCE 0.18.0-internal (was 0.17.0-internal), Compze.Threading 0.16.0-alpha (was 0.15.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.8.2-alpha

- **Internal: built against Compze.Internals.SystemCE 0.17.0-internal, which no longer has `caf()` and its awaitables:** they moved to Compze.Threading. The previous version fails at runtime beside it, with a `TypeLoadException` or `MissingMethodException`. Nothing else changed.
- **Requires newer minor versions of other Compze packages:** Compze.Internals.Logging 0.9.0-alpha (was 0.8.1-alpha), Compze.Internals.SystemCE 0.17.0-internal (was 0.16.0-internal), Compze.Threading 0.15.0-alpha (was 0.14.1-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.8.1-alpha

- **Internal: built against Compze.Internals.SystemCE 0.16.0-internal, whose `caf()` resumes on the thread pool,** which this version requires. The version before fails at runtime against that SystemCE, whose `caf()` returns an awaitable of Compze's own.
- **Requires newer minor versions of other Compze packages:** Compze.Internals.Logging 0.8.1-alpha (was 0.7.0-alpha), Compze.Internals.SystemCE 0.16.0-internal (was 0.10.0-internal), Compze.Threading 0.14.1-alpha (was 0.13.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.8.0-alpha

- **Breaking: `TestingTaskRunner.Run` is now `Start`, and returns nothing,** since the runner observes each actor's task itself, and throws its failure on dispose. A test that awaits one actor itself runs it with the new `RunAsync`, which returns its task, and which the runner observes too. Microsoft.VisualStudio.Threading.Analyzers warned of each call to `Run` that discarded its task (VSTHRD110), and beside `RunAsync`, a `Run` would read as its blocking twin, to readers and the analyzers alike.
- **Requires newer minor versions of other Compze packages:** Compze.Internals.SystemCE 0.10.0-internal (was 0.8.0-internal), Compze.Threading 0.13.0-alpha (was 0.12.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.7.0-alpha

- **Targets .NET 11 (`net11.0`) instead of .NET 10, and is compiled with runtime async:** the runtime, instead of state machines the compiler generates, suspends and resumes its async methods, so live stack traces show the real call chain. An application that uses this version must target .NET 11.
- **Requires newer minor versions of other Compze packages:** Compze.Internals.Logging 0.7.0-alpha (was 0.6.0-alpha), Compze.Internals.SystemCE 0.8.0-internal (was 0.7.0-internal), Compze.Threading 0.12.0-alpha (was 0.11.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.6.0-alpha

- **Every wait has an async counterpart that holds no thread while it waits.** A test that waits synchronously parks its thread for as long as it waits, and in an async test that is a thread-pool thread, one the code under test may need to run on: on a machine with few processors, enough such waits starve the pool. `IThreadGate` gains `TryAwaitAsync`, `ExecuteWithExclusiveLockWhenAsync`, `AwaitLetOneThreadPassThroughAsync`, `AwaitAsync`, `AwaitClosedAsync`, `AwaitQueueLengthEqualToAsync`, `TryAwaitQueueLengthEqualToAsync`, `AwaitPassedThroughCountEqualToAsync` and `TryAwaitPassedThroughCountEqualToAsync`. `IGatedCodeSection` gains `LetOneThreadEnterAndReachExitAsync` and `LetOneThreadPassAsync`. They return plain tasks, so they don't chain the way the synchronous methods do.
- **Async code under test passes through a gate without holding a thread:** `IThreadGateVisitor.AwaitPassThroughAsync`, and `IGatedCodeSection.ExecuteAsync`. Sync and async passes queue at the same gate and pass the same way. The post-pass-through action runs in the caller's execution context, so an ambient transaction that flows across awaits is the caller's there too.
- **`TestingTaskRunner` runs an action on a dedicated thread instead of a thread-pool thread,** since what a test runs there typically blocks, at a gate or in the code under test. It also gains `Run(Func<Task>)` for async functions, which run on the thread pool: before, an async lambda bound to `Run(Action)` and ran as an `async void` the runner could neither await nor see fail.
- **A gate's timeout names the condition it waited for and the thread pool's state,** along with the gate's own, so a timeout caused by a starved pool says so.
- Breaking only for code that implements `IThreadGate`, `IThreadGateVisitor` or `IGatedCodeSection` itself.
- **Requires newer minor versions of other Compze packages:** Compze.Internals.Logging 0.6.0-alpha (was 0.2.0-alpha), Compze.Internals.SystemCE 0.7.0-internal (was 0.2.1-internal), Compze.Threading 0.11.0-alpha (was 0.5.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.5.0-alpha

- Refactoring the public API
- README updates
- Doc comments on every public type and method

## 0.2.1-alpha

- update to the latest Compze.Threading

## 0.2.0-alpha.1

Refactoring.

## 0.1.0-alpha.1

- Initial pre-release
