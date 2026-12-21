---
name: cafs-awaitables-are-in-every-consumers-compiled-code
description: "caf()'s return types are compiled into every package that awaits through caf(); renaming or changing them breaks those packages at run time, so the whole Compze chain must re-release"
metadata:
  node_type: memory
  type: project
  originSessionId: 8fd0f32e-4704-4972-9e57-b99a8bebf7e8
  modified: 2026-12-21T00:06:11.198Z
---

Every `await x.caf()` compiles to a call whose return type is one of the awaitables in `Compze.Threading.Tasks`
(`ThreadPoolResumingTaskAwaitable` and its siblings since 0.32.0). A package built against one Threading version that
calls `caf()` fails at run time (TypeLoadException, MissingMethodException) on a Threading where those types or
`caf()`'s signatures changed, and NuGet doesn't warn.

Seen with Threading 0.32.0 (2026-12-21): Compze.Must, DI, DbPool, Compze.Infrastructure (Logging, Sql, TransactionsBX,
UnitOfWork) and Compze all had to release on 0.32 in order: Must before Threading (see
[[compze-must-names-threading-symbols-a-cycle]]), then Threading, DI and DbPool, Compze.Infrastructure, and Compze.
Applications had to raise them all in one move. TypeIdentifiers, which doesn't call `caf()`, needed no release.

**Why:** a change there costs a release of nearly every Compze fproj, and hours of coordination.

**How to apply:** weigh any change to `caf()`'s awaitable types or signatures as a binary break for the whole Compze
family, above all before 1.0 ([[threading-and-interprocess-go-1-0-soon]]). When one goes ahead: a trial pack at the
release version for the heads first, notices with the release order, and every consumer told to raise in one move. See
also [[heads-told-before-a-breaking-threading-release]].
