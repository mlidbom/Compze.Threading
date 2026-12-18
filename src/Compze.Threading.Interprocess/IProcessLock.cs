namespace Compze.Threading.Interprocess;

///<summary>A lock that one holder at a time can take, whichever process on the machine it is in: every <see cref="IProcessLock"/> made over<br/>
/// the same file is the same lock, and different files are different locks. Taking it returns an <see cref="IProcessLockHold"/>, and disposing the hold releases it.<br/>
/// Each lock is its file, kept for good, so a program's lock files must be a fixed set, never named after what comes and goes, such as the ids of<br/>
/// jobs: for such locks there is <see cref="IProcessLockFamily"/>, which deletes a lock's files once it is released.</summary>
///<remarks>A hold belongs to no thread, unlike a lock on an <see cref="IMutex"/>, which only the thread that took it can release. Any thread may<br/>
/// dispose it, so async code can hold it across awaits, and an xUnit fixture can take it as it is created and release it as it is disposed.<br/>
/// When the holder's process dies, the operating system releases the lock, so a process that crashed or was killed never leaves it held.<br/>
/// Waiting to take it is limited by a <see cref="WaitTimeout"/>, not a <see cref="LockTimeout"/>: a holder may rightly hold it for minutes, so a<br/>
/// long wait is no sign of a deadlock. The lock is not reentrant. A second take waits even on the same thread.</remarks>
///<remarks>On Windows and Linux waiters take the lock in the order they join the queue, across processes and within one process.<br/>
/// Each gets a numbered ticket. Only the first in line tries to take the lock, at most 50 milliseconds between tries.<br/>
/// A timeout, cancellation or process exit gives up that place. Even a take with <see cref="WaitTimeout.Zero"/> respects the queue.<br/>
/// All participants must use a version with ordered waits for the order to be guaranteed. Each ticket locks one byte beyond<br/>
/// the end of the file. On Linux the file system must support open file description locks.</remarks>
///<remarks>The lock is its file, which a holder keeps open in a way that keeps every other holder out.<br/>
/// On Windows the holder opens the file for reading and locks one byte beyond its contents. Earlier Windows versions held the file open for<br/>
/// writing. The two versions exclude each other in either order.<br/>
/// On Unix .NET locks the file with <c>flock</c>. Taking the lock there checks that the file keeps a second holder out and throws if it<br/>
/// cannot, for example when .NET file locking is disabled. On every platform the holder writes its description in <c>{file}.holder</c><br/>
/// beside the lock file. An earlier Windows version reads only the description in the lock file and can miss the current holder's description.<br/>
/// Nothing may delete the lock file while it can be held: on Unix a holder of a deleted file keeps out no one who creates it anew. So its folder<br/>
/// must be one that nothing cleans of files in use, and <see cref="IProcessLock"/> never deletes the file.</remarks>
///<remarks>Nothing else should open the lock's files. What something that does, does to the lock:<br/>
/// On Windows an ordinary reader, which opens a file for reading and shares reading, can read the lock file throughout a hand-over, and changes<br/>
/// nothing. One that has the lock file open without sharing reading, or for writing, makes takes wait until it closes it. One that has<br/>
/// <c>{file}.holder</c> open without sharing its deletion makes a take fail, as the holder can't replace the description meanwhile.<br/>
/// On Unix .NET takes a <c>flock</c> of every file it opens, shared unless it opens the file sharing nothing. So a .NET program can't open a held<br/>
/// lock's file, and while it has a free lock's file open, takes wait until it closes it. One that has <c>{file}.holder</c> open sharing nothing<br/>
/// makes a take fail. A program that locks nothing it opens, such as <c>cat</c>, changes nothing.</remarks>
public partial interface IProcessLock
{
   //review-naming: IProcessLock, after Tessaging's "endpoint process lock". Not a "gate": IThreadGate means a test tool there.
   //review-naming: IProcessLock.New, the factory, as IMonitor.New is named.
   //review-naming: purpose, the parameter of the four takes that says what the lock is to be held for.
   //review-naming: TryTake, Take, TryTakeAsync and TakeAsync, the four takes, as the brief named them.
   //review-naming: LastHoldersDescription, for what the holder that took the lock last wrote of itself.

   ///<summary>The lock that <paramref name="file"/> is, whose folder must exist: every process that takes the lock over that file takes the same lock.<br/>
   /// Who can take it is who can write files in its folder: in a folder of a user's own, it is a lock for that user's processes.</summary>
   ///<remarks>The operating system locks the file itself, so any path to it is the same lock: two spellings of one path, and a link to it too.</remarks>
   public static IProcessLock New(FileInfo file) => new ProcessLock(file);

   ///<summary>Takes the lock for <paramref name="purpose"/> in turn and returns the hold, whose disposal releases it.<br/>
   /// Returns null if the lock is still unavailable when <paramref name="waitTimeout"/> has passed. <see cref="WaitTimeout.Zero"/> gives an<br/>
   /// immediate answer. <paramref name="purpose"/> says what the lock is to be held for, to those who wait for it meanwhile.</summary>
   IProcessLockHold? TryTake(string purpose, WaitTimeout waitTimeout, CancellationToken cancellationToken = default);

   ///<summary>As <see cref="TryTake"/>, but throws a <see cref="TimeoutException"/> on timeout, including the<br/>
   /// <see cref="LastHoldersDescription"/> when available.</summary>
   IProcessLockHold Take(string purpose, WaitTimeout waitTimeout, CancellationToken cancellationToken = default);

   ///<summary>As <see cref="TryTake"/>, holding no thread while it waits.</summary>
   Task<IProcessLockHold?> TryTakeAsync(string purpose, WaitTimeout waitTimeout, CancellationToken cancellationToken = default);

   ///<summary>As <see cref="Take"/>, holding no thread while it waits.</summary>
   Task<IProcessLockHold> TakeAsync(string purpose, WaitTimeout waitTimeout, CancellationToken cancellationToken = default);

   ///<summary>What the holder that took the lock last wrote of itself as it took it: what it holds the lock for, which process it is, on which<br/>
   /// machine, and since when, such as <c>for running the hub, by process 4242 (Hub) on WORKSTATION, since 2026-11-26 10:15:00 +01:00</c>, the<br/>
   /// words a <see cref="Take"/> that gives up says it in. Null if no holder has written it yet, as when one took the lock this instant.<br/>
   /// For whoever is refused the lock, to say who holds it in words of its own.</summary>
   ///<remarks>A holder's release leaves what it wrote, so beside a free lock this describes the holder that released it last: read it when<br/>
   /// a take is refused. An earlier waiter may be next even if the last holder has released the lock. A lock of an<br/>
   /// <see cref="IProcessLockFamily"/> is the exception: its release deletes what<br/>
   /// its holder wrote, so of a free lock this is usually null.</remarks>
   string? LastHoldersDescription();
}
