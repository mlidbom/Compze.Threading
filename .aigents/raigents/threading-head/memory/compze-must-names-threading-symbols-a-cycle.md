---
name: compze-must-names-threading-symbols-a-cycle
description: "Compze.Must depends on Compze.Threading, and Threading's specifications use Must: renaming or removing a Threading symbol Must's compiled code names breaks Threading's own specifications until Must releases first"
metadata:
  node_type: memory
  type: project
  originSessionId: 8fd0f32e-4704-4972-9e57-b99a8bebf7e8
  modified: 2026-12-20T22:25:53.831Z
---

Compze.Must (utilities-head's) depends on the Compze.Threading package, and Threading's specifications use Compze.Must,
with Threading's project in place of the package. So a public Threading symbol that Must's compiled code names can't be
renamed or removed in one Threading release: Threading's specifications fail at run time (TypeLoadException,
MissingMethodException) on the old Must, and a Must built on the new Threading can't exist before that release.

Found 2026-12-20 with the public renames of sibling group 5: Must 0.20.0's `MustActions.ThrowAsync` awaited through
`caf()`, so it named `TaskAwaitableResumingOnTheThreadPool`. utilities-head's fix: Must 0.21.0, built on Threading 0.31.0,
awaiting with plain `ConfigureAwait(false)` there (an exception to Utilities' AwaitThroughCafPolicy, put to Magnus).

What Must's compiled code still names, per utilities-head on 2026-12-20: `IMonitor`, `IMonitor.New()` and
`IMonitor.Locked`, in `MustSerialization`. utilities-head asks that they stay as they are through 1.0, or that it's told
first.

**Why:** the cycle makes such a rename need a Must release before Threading's, coordinated with utilities-head.

**How to apply:** before deciding or proposing a rename or removal in Threading's public API, check whether Must's
compiled code names it (search the Must dll for the sname). If it does, agree the order with utilities-head first: a
Must that no longer names it, released before Threading. Consumers that raise Threading past such a release raise Must
with it. See also [[heads-told-before-a-breaking-threading-release]].
