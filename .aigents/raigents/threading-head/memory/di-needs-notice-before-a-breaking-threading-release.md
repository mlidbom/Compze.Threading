---
name: di-needs-notice-before-a-breaking-threading-release
description: Compze.DependencyInjection uses the Compze.Threading package; tell di-head before each breaking Compze.Threading release
metadata:
  node_type: memory
  type: project
  originSessionId: adb93aea-57f6-47ac-aa23-e90a9f865b15
  modified: 2026-12-19T12:10:12.091Z
---

di-head leads Compze.DependencyInjection, extracted into an fproj of its own on 2026-12-19. DI uses the
Compze.Threading package, and di-head asked (2026-12-19) for notice before each breaking Compze.Threading release. In
return it tells me before a breaking DI release, should Threading ever use DI.

**Why:** DI has to prepare its move onto a breaking release, as Compze and DbPool do.

**How to apply:** add di-head to those told before a breaking release, beside compze-owner-rep and dbpool-head in the
role's "With the other fprojs", and to those told when the shared feed serves a Compze.Threading release. See also
[[loynks-needs-notice-before-a-threading-minor]].
