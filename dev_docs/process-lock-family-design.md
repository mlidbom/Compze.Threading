# Design: a family of process locks named within a folder

A design written 2026-12-09 on topic `0bc908de8f97441fb8dc6e5dcde48732`, approved by Magnus the same day. Increment 1 is built, for
Compze.Threading 0.23.0-alpha: 0.22.0-alpha went out first, with the `caf()` CA2000 suppressor.

## The headline

- **One new public interface, `IProcessLockFamily`:** a factory over a folder, and `LockNamed(name)`, which returns an
  ordinary `IProcessLock`. A consumer takes and releases that lock as any other, and never sees a file.
- **Safe deletion by one rule the family keeps:** a name's files are opened only while holding the family's
  *guard* shared, and deleted only while holding it exclusively, by whoever holds that name's lock. The guard is a file
  of the family's own, which it never deletes. With that rule no take can race a deletion, on Windows or on Unix.
- **No waiting between names:** shared holds of the guard never exclude each other. Only a deletion holds it
  exclusively, for a few file operations (about 0.3 ms measured on Windows), and a deletion never waits itself: if a
  take is under way, the deletion is skipped and left for later.
- **Free files are deleted twice over:** by each release (*release-deletion*) and, for what crashed holders leave, by a
  *first-use-sweep* when a process first takes a lock of the folder.
- **Waiting doesn't change yet, and I recommend it waits:** once names don't wait for each other, a wait is only a real
  handover of one name, and each 50 ms try is now cheap, writing nothing. Waking on release and first-come-first-served
  are an increment of their own, for `IProcessLock` and families together (section 6).
- **Tessaging moves to a new lock domain on the family.** `TommandRunnerLockDomain`'s locking goes: its domain lock,
  `RunnerLock`, its sweep and its retry loop. The database row's fence keeps processes of earlier versions apart from
  the new one's (section 9).

## 1. The problem

- **An `IProcessLock` is its file,** which a holder keeps open in a way that keeps other holders out. Nothing may delete
  the file while the lock can be held: on Unix, a holder of a deleted file keeps out no one who creates the file anew.
  So `IProcessLock` never deletes its file.
- **The leak:** a consumer that makes a lock per id that comes and goes, such as Tessaging's tommand runner lock per
  endpoint and store, leaves a file per id for good. Specifications making a store per scenario piled up 2.4 million.
- **Tessaging's guard since 0.33.3:** every take of a runner lock, and each process's one sweep of free runner locks,
  happens under one exclusively held domain lock. It's safe, but only Tessaging has it, every take on the machine waits
  for every other, waiters retry every 50 ms, and every try writes a holder description of the domain lock.

## 2. The public API

```csharp
namespace Compze.Threading.Interprocess;

public partial interface IProcessLockFamily
{
   //review-naming: IProcessLockFamily, for the process locks named within one folder.
   //review-naming: IProcessLockFamily.New, the factory, as IProcessLock.New is named.
   //review-naming: LockNamed and its parameter lockName, for one lock of the family.

   public static IProcessLockFamily New(DirectoryInfo folder) => ...;

   IProcessLock LockNamed(string lockName);
}
```

```csharp
var runnerLocks = IProcessLockFamily.New(folder);
using var hold = await runnerLocks.LockNamed($"{endpointId}-{storeId:N}")
                                  .TakeAsync("running at-least-once tommands", WaitTimeout.Infinite, cancellationToken);
```

- **What a family is:** the process locks named within one folder. Every family made over the same folder, in any
  process on the machine, is the same family: one lock name is one lock.
- **What a consumer gets:** `IProcessLock`, unchanged, with its four takes and `IProcessLock.FindLastHolderDescription`. Nothing new to
  learn but the factory and `LockNamed`.
- **A lock name is any string that isn't blank,** compared ordinally, so "A" and "a" are two locks on every operating
  system. The family names the lock's file after a hash of the name (the first 16 bytes of its SHA-256, in hex), so no
  rule of a file system's names reaches the API. That is how Compze's database process locks
  (`IDatabaseProcessLocks`, in Compze.Sql.Common) treat their lock names too. The cost: the folder shows hashes, and a
  human finds a lock by the purpose its holder wrote.
- **The folder must exist,** as for `IProcessLock.New`, and is the family's alone: nothing else may create, delete or
  open files in it, and nothing may clean it of files in use. Who can take the locks is who can write in it.
- **Not disposable:** a family holds nothing open between takes.
- **Its files are a format kept across versions:** processes built against different versions of
  Compze.Threading.Interprocess share a family's folder, so the file names, the hash and the guard can't change without
  the two versions failing to exclude each other. That's the same promise `IProcessLock` keeps for its file.

`IProcessLock`'s remark that "a holder's release leaves what it wrote" holds for `IProcessLock.New` only: a family's
release deletes it, so `IProcessLock.FindLastHolderDescription` of a free lock of a family is null. Its doc says so.

## 3. The files, and the rule that makes deletion safe

The family's folder holds:

| File | What it is | Deleted |
|---|---|---|
| `family.guard` | The guard: opened shared by everything that opens a name's files, exclusively by a deletion | Never |
| `{hash}.lock` | A name's lock file, locked exactly as `IProcessLock`'s file is | By release-deletion, or the first-use-sweep |
| `{hash}.lock.holder` | What the holder wrote of itself, as `IProcessLock` writes it | With the lock file, before it |
| `{hash}.lock.holder.pending` | On Windows, the description being written | With the lock file, before it |

**The rule:**

- **Every opening of a name's files happens while holding the guard shared:** a take's try, a read of the holder's
  description, and the Unix take's check that its file keeps a second holder out. A try that finds the lock held closes
  the file before it lets go of the guard, so outside the guard only the lock's holder has the file open.
- **Every deletion of a name's files happens while holding the guard exclusively, by whoever holds that name's lock,**
  which may be the releasing holder itself or the first-use-sweep, having taken a free lock.

**Why no take can race a deletion.** On Unix, two holders at once needs one process holding a lock on a deleted file
while another creates the file anew. A process can only come to hold a file it opened, and it opens it only under the
shared guard. While a deletion holds the guard exclusively, no one else is opening the file, no one else holds its lock
(the deleter does), and no one else has it open at all (by the first part of the rule). So once deleted, the file is
held by no one and can be opened by no one. On Windows the rule is enough by itself; Windows adds a second reason: it
refuses to delete a file that anyone has open without delete sharing, which no family handle allows.

**How the guard is shared or exclusive, with nothing but .NET's own file sharing:**

- **Unix:** .NET locks every file it opens with `flock`: exclusively (`LOCK_EX`) when opened with `FileShare.None`,
  shared (`LOCK_SH`) otherwise, never waiting (`LOCK_NB`), and it throws if another holder's lock conflicts (read in
  .NET's `SafeFileHandle.Unix.cs`). So the guard is opened for reading with `FileShare.Read` to hold it shared, and with
  `FileShare.None` to hold it exclusively. Where .NET's file locking is turned off, a name's take already throws, as
  `IProcessLock`'s does, so the family never deletes without working locks.
- **Windows:** sharing modes. Held shared: opened for reading, sharing reading. Held exclusively: opened for reading,
  sharing nothing, which fails while anyone has it open, and keeps everyone out meanwhile. Another program reading the
  guard, as a scanner may, only makes a deletion skip.

No platform invocation is needed, and the name's lock file is `IProcessLock`'s own `ProcessLockFile`, reused.

## 4. Taking, releasing, deleting

**A take's try:** hold the guard shared; try the name's lock file, creating it if missing, as `IProcessLock` does, and
write the holder's description; let go of the guard. A try that finds the guard held exclusively waits for that
deletion, a fraction of a millisecond, and doesn't count it against the wait: so `TryTake` with `WaitTimeout.Zero` of a
free name always succeeds. Waiting for a held name is `IProcessLock`'s: a try every 50 ms (section 6).

**Release, with release-deletion:** try to hold the guard exclusively, without waiting.

- **If it holds it:** delete the holder's description, close the lock file, delete the lock file, let go of the guard.
  The lock file is closed before its deletion, as Windows requires; under the exclusive guard no one can open it
  meanwhile.
- **If a take is under way anywhere in the family:** close the lock file and leave the files. A later release of the
  name, or a first-use-sweep, deletes them.
- **Either way the lock is released,** whatever the deletion does: the lock file's closing is in a `finally`.

**The first-use-sweep:** the first take in a process of a lock of a folder goes through every `{hash}.lock` file in it,
and for each, holding the guard exclusively without waiting: takes the lock without waiting and without describing
itself, and if it got it, deletes the name's files as a release does. It holds the guard per file, never for the whole
sweep, so takes never wait for a sweep, only for one file's deletion.

**Crashes:** a holder that dies leaves its lock file, free, since the operating system closes it. A crash during a
deletion leaves the lock file alone, as the descriptions are deleted first, and a guard held exclusively is let go by
the operating system. Either way it's a free file, which the next release of the name or the next first-use-sweep
deletes.

## 5. When free files are deleted, and what it costs

**Both on release and at first use.** Release-deletion keeps the folder from growing with use, even in a process that
runs for months with ever-new names. The first-use-sweep removes what crashes left, and what releases skipped.

Rough costs, measured once on Magnus's machine, under whatever load it had, in `%LOCALAPPDATA%`, which Windows Defender
scans, 2,000 files each, from PowerShell, so with some overhead of its own:

| Operation, Windows | ms |
|---|---|
| Opening an existing lock file and locking it | 0.07 |
| Creating a lock file and locking it | 0.17 |
| Opening and closing the guard | 0.06 |
| Deleting a file | 0.10 |

- **Per take:** one guard opening more than `IProcessLock`; with release-deletion, the take usually creates the file
  rather than opening it: about 0.15 ms more in all.
- **Per release:** the guard and two deletions, about 0.3 ms, skipped when a take is under way.
- **A first-use-sweep:** about 0.35 ms per file it finds, on Windows: a folder of a thousand free files costs about a
  third of a second, once per process, and ten thousand about 3.5 s. With release-deletion such a folder only comes from
  a thousand crashes. Unix is much cheaper per file.
- **For comparison:** Tessaging 0.33.3's sweep costs the same per file, but holds its domain lock for the whole sweep,
  so every start on the machine waits for it.

## 6. Waiting: unchanged now, and waking on release weighed

**What changes now:** only what a try costs. A waiting take of a family's lock tries every 50 ms, as `IProcessLock`
does, and a try is two file openings and no writes. A waiting tommand runner start in 0.33.3 took the domain lock every
50 ms, writing its holder description each time.

**Why I'd stop there for now:** the waits that made starts queue, on topic `e85dc914cf45421da3575d34e5ecbddf`, were
waits between different runner locks, for the one domain lock. Those are gone. What's left is a wait for the same name,
a real handover, such as a second process starting an endpoint that already runs: a wait of minutes or for good, where
noticing the release 50 ms late costs nothing worth the machinery. Fairness is the remaining value.

**What waking on release and first-come-first-served would take** (topic `3d9caae0fbdb42e79dc373c4de07d1aa`):

- **It belongs to `IProcessLock`, not the family:** a family's lock is a process lock with `IProcessLock`'s waiting,
  so whatever `IProcessLock` gets, families get.
- **Windows has the real thing:** a lock request on the file that waits in the kernel (`LockFileEx`, overlapped, so
  it holds no thread and `CancelIoEx` cancels it). It wakes on release and on the holder's death, and as far as I know
  Windows grants waiting requests in the order they were made, though that isn't documented. With the family, the
  handle is opened under the shared guard and keeps the file from deletion while it waits, so the rule of section 3
  holds.
- **Unix has nothing .NET can cancel:** a waiting `flock` can't be cancelled or awaited, and .NET can't keep a file open
  while another holds it locked. There, order means the ticket files of `3d9caae0fbdb42e79dc373c4de07d1aa`, with the
  first in line trying the lock. Tickets have names that are never reused, so they need no guard.
- **A cheaper middle way, which I don't recommend:** a counter in a memory-mapped file that each release raises, which
  waiters poll, as `IAwaitableMutex` does. It makes a waiting try free and early waits quicker, but still polls, and a
  holder's death raises nothing, so it needs a slow fallback.

**Decided:** Magnus, 2026-12-09, on topic `0bc908de8f97441fb8dc6e5dcde48732`: waking on release "later if ever".
Serving waiters in order stays on `3d9caae0fbdb42e79dc373c4de07d1aa`.

## 7. File writes per take: what the design removes

Per exactly-once endpoint start, on Windows:

| | Tessaging 0.33.3 | On the family |
|---|---|---|
| Lock files opened and locked | 3: the domain lock twice, the runner lock | 1, and the guard opened without a write |
| Holder descriptions, each a new temporary file and a move | 3 | 1 |
| At the endpoint's stop | the runner lock closed | and its two files deleted |
| Each 50 ms of a waiting start | the domain lock taken, its description written, the runner lock tried | the guard opened, the runner lock tried, nothing written |

- **Of `IProcessLock`'s 46 s on topic `0bc908de8f97441fb8dc6e5dcde48732`:** Tessaging's domain lock made two of every
  three holds at a start, and every write of a waiting one. I can't split the 46 s exactly without the trace.
- **What stays:** each take of a lock still writes its holder's description as a temporary file and a move, as
  `IProcessLock` does today.
- **`InterprocessObjectFile.CreateIfMissing`'s 22 s:** the family doesn't touch it. That is `IInterprocessObject`
  creating its file, staged and moved, for each new object, such as each new `InterprocessEndpointRegistry` of the
  specifications. It's a fix of its own, from topic `f8e0ce66b99c43be9983068698b6e186`, which rides with increment 1:
  section 8a.

## 8. The documentation that changes

- **`IProcessLock`:** its summary says that each lock is a file kept for good, so its files must be a fixed set, never
  named after ids that come and go; and that for such locks there is `IProcessLockFamily`.
- **`IInterprocessObject.NewGlobal`:** each object's file and its signal are kept for good, `Delete` removes the value
  but not the signal, and files must never be named after ids that come and go.
- **`IAwaitableMutex.Global` and `IAwaitableProcessShared.Global`:** the same of their signal files, as the same trap.
- **The README:** a section for the family, and "The file is the identity" saying which files are kept for good.

## 8a. `IInterprocessObject` creates its file in place

From topic `f8e0ce66b99c43be9983068698b6e186`, which `compze-owner-rep` put into increment 1 as a commit of its own, to
be built only if it holds up, and only cheaply: it's about 1.2% of the hub's specifications.

**Today:** under the object's mutex, a new instance that finds no file writes `{file}.pending` whole, header and default
value, then moves it into place. A process killed meanwhile leaves no file at the path.

**In place:** under the mutex, the instance writes the file at its path, with the header's format word 0, then the slot
capacity, the commit word, the default value and the file's full length, and writes the format word last.

**The guarantee: a process killed at any point while creating the file leaves a file that reads as missing, never as
broken.** A kill leaves no file, an empty file, or one at least a header long whose format word is 0, which this version
already writes into a deleted file to mean "gone, map the object's file again". The creator writes the whole header in one
write, so a kill never leaves a file of 1 to 15 bytes. So *incomplete* means: empty, or at least a header long with a
format word of 0. A file of 1 to 15 bytes stays what it is today, unreadable, as an earlier version's file with a short
value is, and is never written over (as built: the design first counted any file shorter than a header as incomplete). Every place that meets the file follows that, all under the
object's mutex, which a killed creator abandons and the next taker gets:

| Who meets the file | Today, given an incomplete file | In place |
|---|---|---|
| A new instance (`CreateIfMissing`) | not missing, so it creates nothing, and reads fail | creates the file anew, in place |
| A read or update of an open instance (`Mapping.Of`) | `InterprocessObjectDeserializationException` | `FileNotFoundException`, as for a deleted object, until a new instance creates it |
| `ReplaceIfUnreadable` | replaces it, keeping a copy | writes nothing and returns null, as for a deleted object |
| `Delete` | deletes it | deletes it |

- **No instance can have an incomplete file mapped:** `Mapping.Of` refuses one, and only the creator writes it, under
  the mutex.
- **What it gives up:** nothing that I can find. A pre-format version wrote its content's length, then its content, so its
  file with format word 0 would be 4 bytes long, which stays unreadable.
- **Specified:** a child process killed while it creates an object with a large `maxBytes`, once its file appears, after
  which a new instance reads the default and an open one finds no file; and files made by hand, empty, shorter than a
  header, and with format word 0, as the specifications of other format versions already make them.
- **Measured:** creating an object whose file doesn't exist, in `%LOCALAPPDATA%`, which Defender scans, with
  `InterprocessObjectCreationBenchmarks` on Magnus's machine while it was quiet, once each: 840 µs (±52) staged and moved,
  579 µs (±12) in place, and half the allocation.
- **If it doesn't hold up when built, or grows past a small change:** left out, with why on
  `f8e0ce66b99c43be9983068698b6e186`.

## 9. Tessaging moves onto the family

**What goes:** `TommandRunnerLockDomain.RunnerLock`, the domain lock (`lock-domain.lock`), the sweep and its
`SweptByThisProcess`, and the 50 ms retry loop of `TakeRunnerLockAsync`. **What stays** is the lock domain's identity, which the runner row records:
its folder, its id, and the machine's id. That is about 30 lines; whether it keeps the sname
`TommandRunnerLockDomain` or folds into `TommandRunnerOwnership` is a call for when it's built.

- **Its folder, which an endpoint can now be told:** by default `%LOCALAPPDATA%\Compze\TommandRunners`, as today. In
  it, this version keeps its id in `domain.id` and the family's folder in `locks`, beside the files earlier versions
  keep there (`lock-domain.id`, `lock-domain.lock` and their runner locks), which they alone touch: their sweep reads
  only the folder's own files, not `locks`.
- **The public way to name the folder** (Magnus's yes on topic `8c79ced0b998437584ea4df09efddb63`):
  `ExactlyOnceEndpointBuilder.KeepTheTommandRunnerLocksIn(DirectoryInfo folder)`, marked `review-naming:`, declared at
  most once, as `RetryPolicy` is. It replaces the internal `UseTestDirectoryForTommandRunnerLocks`, and Compze's testing
  host calls it instead. Its doc says:
  - **What the folder is:** where the endpoint's tommand runner lock domain is kept, its locks and its id. Every process
    that may run the same endpoint against the same store on the machine must name the same folder, or none: a process
    naming another is another lock domain, which the runner row refuses while the first one's generation is open.
  - **What it must be:** a folder that persists across restarts, since losing it loses the domain's id, and an open
    generation can then only be taken over by administrative recovery; and one nothing cleans of files in use, as the
    family requires.
  - **Who needs it:** a deployment whose local application data isn't on a persistent volume, and a program that hands
    Compze its user's folders rather than have it read `LOCALAPPDATA`, such as Cloyt's specifications, whose hub
    processes now take their runner locks in Magnus's folder.
- **Its id, created once without a domain lock:** under the family's lock named `lock domain id`, read the file, or
  write it, as a temporary file moved into place.
- **The runner lock:** `LockNamed($"{endpointId}-{storeId:N}")`, taken with `WaitTimeout.Infinite`, and its
  `IProcessLockHold` kept in `HeldByThisProcess`, as `RunnerLock` is now, so that a failed stop's hold is never let go by
  the finalizer.

**The guarantee: one tommand runner per endpoint and store on a machine at a time.** Two layers, as today: the runner
row's generation in the database, which fences every machine, and the lock, which tells this machine's processes apart
and proves a crashed holder dead.

1. **A start:** takes the name's lock, then opens a generation in the row. Unchanged.
2. **A second process starts the same endpoint against the same store:** its take waits until the first stops. The
   first closes its generation, then releases, and its files may be deleted. The second's next try creates the file
   anew if need be, takes the lock, and finds no open generation. The two never hold the lock at once: the lock keeps
   them apart, and section 3's rule keeps a deletion from giving the second a new file while the first holds the old.
3. **The holder crashes:** the operating system releases the lock, and its file stays. A restart on the machine takes
   the lock, finds the open generation of its own domain and machine, and takes over, as today: holding the lock proves
   the earlier holder dead. The file is deleted at this holder's release, or by a first-use-sweep.
4. **The holder hangs:** the second waits, as today. No lease.
5. **Another machine:** the row refuses while a generation is open. Unchanged.
6. **Other endpoints and stores meanwhile:** never wait for this one, except for a deletion's fraction of a millisecond.
7. **A failed stop that leaves a writer alive:** the hold stays held until the process dies, as today.
8. **An earlier version of Tessaging on the same machine:** its runner locks are other files, in another folder, so the
   two versions' locks don't exclude each other. That's why the new version gets a lock domain of its own, with a new
   id: the row then keeps them apart. While an earlier version's generation is open, the new version refuses to start
   the endpoint, with the message the row already gives for another lock domain. After a clean stop the generation is
   closed and the new version opens its own; an earlier version starting after that refuses in turn.
   - **After an earlier version's crash, the migration shim:** the new version, finding an open generation of the
     earlier version's lock domain on this machine, takes the earlier version's runner lock itself, under that
     version's domain lock, without waiting. If it gets it, the earlier process is dead: it closes that generation in
     the row and starts. If not, an earlier process runs the endpoint, and it refuses as above. Starting the earlier
     version again may not be feasible, so no manual step is left (Magnus, 2026-12-09, on topic
     `0bc908de8f97441fb8dc6e5dcde48732`). It's temporary: deleted in a later release, once no deployment runs an
     earlier version, and the changelog then says to upgrade through the release that has it.
9. **The earlier versions' files in the folder:** left alone; the changelog says they can be deleted once no earlier
   version runs on the machine.

**How this fits topic `8dfbee239d574bcb96f595e8840bfcbe`:** the family changes only how the machine's layer keeps its
files. The two layers stay as they are. Automatic failover to another machine, if wanted, would be a change to the
database layer, such as a lease, and the family would stay the machine's layer under it.

## 10. Specifications

In `test/Compze.Threading.Specifications/IProcessLockFamily_`, black-box, through the public API, with child processes
as `IProcessLock_` has, run on Windows and on Linux in CI:

- **One name excludes:** a second holder, in this process or another, waits for the first, and takes it once released.
- **Names don't exclude each other:** while many names are held, by several processes, a `TryTake` with
  `WaitTimeout.Zero` of a free name always succeeds, also while other names are being released and their files deleted.
- **Names are ordinal:** "A" and "a" are two locks.
- **Files go:** once every lock is released, the folder holds only the guard.
- **A killed holder:** its lock is free at once, and its file is gone after another process's first take.
- **No two holders, under deletion:** several processes, with several threads each, take and release a few names over and
  over, and an interprocess object counts each name's holders, which must never pass one.
- **What a refused take says:** `Take`'s timeout and `IProcessLock.FindLastHolderDescription` name the lock and its holder.
- **The arguments:** the folder must exist, and a lock name must not be blank.

## 11. Increments

1. **Compze.Utilities, Compze.Threading 0.23.0-alpha:** `IProcessLockFamily`, the take loop shared with `IProcessLock`,
   the documentation of section 8, the README, the changelogs and the specifications; and, as a commit of its own,
   `IInterprocessObject` creating its file in place (section 8a), if it holds up. Verified with
   `C-Verify-ReleaseCommit` and a CI run, released by tag on `compze-owner-rep`'s go.
2. **Compze:** Tessaging takes Compze.Threading 0.23.0-alpha and moves onto the family, as in section 9, with
   `ExactlyOnceEndpointBuilder.KeepTheTommandRunnerLocksIn`, the migration shim and its changelog's upgrade note. Prepared after asking
   `compze-owner-rep`, released through its freeze. At its release, tell `tests-move-to-in-memory-doubles`
   (`aigent:dd38e434d807476e94ba8882b938d67d`), which then has Cloyt's specifications hand their hub processes the
   test folder.
3. **Not planned:** waking on release, "later if ever" (section 6).

## 12. What Magnus decided

Magnus's go, 2026-12-09, on topic `0bc908de8f97441fb8dc6e5dcde48732`, on increments 1 and 2, as recommended:

1. **Lock names hashed into file names,** any string, the same on every system.
2. **Deletion on release and at first use.**
3. **Waking on release:** "later if ever" (section 6).
4. **Tessaging's upgrade:** a new lock domain, with the temporary migration shim of section 9.
5. **The snames,** marked `review-naming:` for his later pass: `IProcessLockFamily` (or `IProcessLocks.InFolder`,
   mirroring `IDatabaseProcessLocks`), `New`, `LockNamed` and `lockName`. The topics called a lock name a "key": the
   design follows `IDatabaseProcessLocks`' "lock name" instead.

## Considered and not chosen

- **No guard, deleting only what no one has open:** possible on Windows alone. On Unix a take would have to check, once
  it holds a file, that it's still the file at its path, which needs inode numbers that .NET doesn't give; marking
  deleted files instead fails when the deleter crashes between marking and deleting.
- **A system mutex as the guard:** takes would exclude each other, if only for microseconds each.
- **`IProcessLock` deleting its own file on release:** it would break the exclusion between processes of different
  versions, which `IProcessLock` promises, as an earlier version doesn't know to keep the rule.
- **The guard file named as Tessaging's domain lock, `lock-domain.lock`,** so that processes of Tessaging 0.33.3 and the
  new version exclude each other in the same folder: it bakes Tessaging's file into the library, and versions before
  0.33.3 would still not be excluded.
