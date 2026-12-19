---
name: threading-and-interprocess-go-1-0-soon
description: "Magnus intends Compze.Threading and Compze.Threading.Interprocess to go 1.0 soon; nothing whose interface he isn't confident in goes in before"
metadata:
  node_type: memory
  type: project
  originSessionId: adb93aea-57f6-47ac-aa23-e90a9f865b15
  modified: 2026-12-19T16:17:47.976Z
---

Magnus, 2026-12-19: "I fully intend for Threading and Threading.Interprocess to go 1.0 soon". He gave no date and no
plan, and said "do not start any work" toward it.

On the same topic he kept Compze's async locks, `IThrowOnReentrancyAsyncLock` and `IAsyncLock`, out of Threading: "I'm
not terribly confident in the stability of the interface of the async lock." They stay in Compze.Internals.SystemBX,
whose consumers are his own fprojs. Revisit after 1.0, if their interface has settled.

**Why:** a 1.0 promises a stable public API, so what goes in before must be an interface he's confident in.

**How to apply:** weigh every proposed addition to the public API of these two packages against the 1.0. Start no
1.0 work until he asks for it. Compze.Threading.Testing wasn't named.
