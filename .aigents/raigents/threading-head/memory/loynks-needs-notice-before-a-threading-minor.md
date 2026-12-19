---
name: loynks-needs-notice-before-a-threading-minor
description: "Loynks caps Compze.Threading below the next minor; it needs notice, with breaking API changes, before each Compze.Threading minor release, and none for patches or the other two packages"
metadata:
  node_type: memory
  type: project
  originSessionId: adb93aea-57f6-47ac-aa23-e90a9f865b15
  modified: 2026-12-19T11:50:27.887Z
---

loynks-owner-rep asked (2026-12-19) for notice before each **minor** release of Compze.Threading, with its breaking API
changes. Patch releases, and Compze.Threading.Interprocess and Compze.Threading.Testing releases, need none: Loynks uses
only Compze.Threading at run time. On 2026-12-19, Loynks 0.3.3-alpha depended on Compze.Threading `[0.29.0, 0.32.0)`.

**Why:** Loynks caps Threading below the next minor, and Cloyt can't take a new minor until Loynks releases with a wider
range.

**How to apply:** send the notice before starting `C-Release` for a Compze.Threading minor, so that Loynks can test and
widen its range. Compze also needs notice before any breaking release: see the role's "With the other fprojs".
