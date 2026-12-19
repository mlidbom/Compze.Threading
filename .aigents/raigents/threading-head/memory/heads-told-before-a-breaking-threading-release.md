---
name: heads-told-before-a-breaking-threading-release
description: "The fprojs extracted from Compze on 2026-12-19 that use Threading, beyond those the role names; tell their heads before a breaking release, and when the shared feed serves one"
metadata:
  node_type: memory
  type: project
  originSessionId: adb93aea-57f6-47ac-aa23-e90a9f865b15
  modified: 2026-12-19T21:40:36.404Z
---

Beyond compze-owner-rep and dbpool-head, whom the role names, these heads asked on 2026-12-19 to be told:

- **di-head, Compze.DependencyInjection:** uses the Compze.Threading package. Tell it before a breaking Compze.Threading
  release, and wait until its move is ready. It tells me before a breaking DI release, should Threading ever use DI.
- **ti-head, Compze.TypeIdentifiers:** Compze.TypeIdentifiers and Compze.TypeIdentifiers.Sql.Common use
  Compze.Threading; its specifications use Compze.Threading.Testing. Tell it before a breaking release of either, and
  wait until its move is ready: TypeIdentifiers releases before Compze, which uses it.
- **infra-head, Compze.Infrastructure** (the fproj Compze.Internals, and its head internals-head, until the evening of
  2026-12-19; package ids unchanged): Compze.Internals.Logging, Compze.Internals.Logging.Serilog and
  Compze.Internals.Sql.Common use Compze.Threading; Compze.Sql.InternalSpecifications uses Compze.Threading.Testing. It
  asked on 2026-12-19 for notice before a breaking release of either, and when the shared feed serves one.

All are also told when the shared feed serves a release of a package they use.

**Why:** each must prepare its move onto a breaking release, as Compze and DbPool do, and TypeIdentifiers must move
before Compze can.

**How to apply:** before a breaking release, tell these with compze-owner-rep and dbpool-head, and order the waits:
TypeIdentifiers' move, then Compze's. Magnus decides whether they go into the role's "With the other fprojs". See also
[[loynks-needs-notice-before-a-threading-minor]].
