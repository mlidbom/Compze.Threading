---
name: heads-told-before-a-breaking-threading-release
description: "Who to tell before a breaking Threading release, and when the feed serves one: the heads beyond those the role names, with the peer names in use since 2026-12-20"
metadata:
  node_type: memory
  type: project
  originSessionId: adb93aea-57f6-47ac-aa23-e90a9f865b15
  modified: 2026-12-21T00:06:20.458Z
---

The role's compze-owner-rep and loynks-owner-rep are, as peers, **compze-head** and **loynks-head** (2026-12-20).

Beyond them and dbpool-head, whom the role names, these want notice before a breaking release, and word when the shared
feed serves one:

- **di-head, Compze.DependencyInjection:** uses Compze.Threading, and its libraries call `caf()`. Wait until its move is
  ready; it releases right after Threading.
- **ti-head, Compze.TypeIdentifiers:** uses Compze.Threading (only `IThreadShared.New`, no `caf()` in 2026-12) and, in
  its specifications, Compze.Threading.Testing. Wait until its move is ready.
- **infra-head, Compze.Infrastructure:** Logging, Sql, TransactionsBX and UnitOfWork use Compze.Threading and call
  `caf()`; its specifications use Compze.Threading.Testing. It wants a trial pack before it moves, and my go once the
  feed serves the release.
- **tessaging-head, Compze.Tessaging:** in its own repository since 2026-12, and wants to be told directly, not through
  compze-head (2026-12-24). It uses all three packages, and brings Threading and Interprocess to the applications that
  use it. Wait until its move is ready.
- **dbpool-head, before a release that drops Compze.Underscore:** the DbPool packages up to 0.45.0-alpha use Compze.Unit
  and get it only through Compze.Threading, by way of Compze.Underscore, so dropping it breaks them at run time
  (2026-12-24). I recommended that DbPool reference Compze.Unit itself.
- **utilities-head:** Compze.Must uses Compze.Threading: see [[compze-must-names-threading-symbols-a-cycle]].
- **When the feed serves it, also the applications' heads:** cloyt-head, deskmancer-head, jastudio-head; and for
  Compze.Threading.Interprocess, kymo-head (Kymo) and royder-head (resharper-mcp) too.

The 0.32.0 release (2026-12-21) went: trial pack at the release version to infra-head, di-head and dbpool-head; Must
first; Threading; DI and DbPool; Compze.Infrastructure; Compze. See [[cafs-awaitables-are-in-every-consumers-compiled-code]].

**Why:** each must prepare its move onto a breaking release, and packages compiled against the old Threading may fail
at run time on the new one.

**How to apply:** before a breaking release, tell all of these with the changes and the release order, offer a trial
pack (`C-Prepare-Release` first, then `C-Pack`, so that it sorts above the current release), and wait for the moves the
role and this memory name. See also [[loynks-needs-notice-before-a-threading-minor]].
