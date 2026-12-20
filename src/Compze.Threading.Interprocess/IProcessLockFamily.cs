namespace Compze.Threading.Interprocess;

///<summary>The process locks named within one folder: <see cref="LockNamed"/> returns the <see cref="IProcessLock"/> of a lock name, taken and<br/>
/// released as any other. Every family made over the same folder, in any process on the machine, is the same family: one lock name is one lock.<br/>
/// For locks named after what comes and goes, such as one per job or per tenant: the family deletes a lock's files once it is released, which<br/>
/// <see cref="IProcessLock.New"/> can't, as each of its locks is a file kept for good.</summary>
///<remarks>A lock name is any string that isn't blank, compared ordinally, so "A" and "a" are two locks on every operating system. Different names<br/>
/// never wait for each other. On Windows and Linux, each lock serves its own waiters in order, as <see cref="IProcessLock"/> does.<br/>
/// A family holds nothing open between takes, so it isn't disposable.</remarks>
///<remarks>The folder must exist, and is the family's alone: nothing else may create or delete files in it, nor clean it of files in use, and nothing<br/>
/// else should open them. Who can take its locks is who can write files in it. Each lock name in use has a lock file there, named after a hash of<br/>
/// the name, beside the files its holder describes itself in. A release leaves the lock file in place while anyone waits for it.<br/>
/// Otherwise it deletes the files, unless another lock of the family is being taken at that<br/>
/// instant, and the first take of a lock of the folder in each process deletes those of every free lock: what such releases, and holders that<br/>
/// died, left. So once every lock is released, the folder soon keeps only the family's guard, <c>family.guard</c>, which every take holds for an<br/>
/// instant, and which the family never deletes. Processes built against different versions of Compze.Threading.Interprocess share these files, so<br/>
/// they are a format kept across versions.</remarks>
///<remarks>The guard is what makes deleting a lock's files safe. Every take holds the guard shared while it opens a lock's files, as does every<br/>
/// read of what a holder wrote. A deletion holds it exclusively, as the holder of that lock. Nobody can join the queue or take the lock<br/>
/// during deletion. On Unix a holder of a deleted file would keep out no one who creates the file anew. A deletion never waits for the<br/>
/// guard: one that finds it held leaves the files for later. A take waits for a deletion, which holds the guard for a fraction of a millisecond, and<br/>
/// doesn't count that against its <see cref="WaitTimeout"/>.</remarks>
///<remarks>What something else that opens a lock's files does to the lock is as for any <see cref="IProcessLock"/>. What it does to the family,<br/>
/// besides: on Windows, a lock file that it has open without sharing its deletion stays, free, where a release or a process's first take can't<br/>
/// delete it, until a later release of the lock, or another process's first take, can. One that has a lock's <c>.holder</c> file open without<br/>
/// sharing its deletion makes such a first take fail instead, and such a release throw, the lock released all the same. Whatever has<br/>
/// <c>family.guard</c> open, on Unix a program that locks what it opens, as .NET does, keeps the family from deleting any lock's files meanwhile;<br/>
/// one that has it open sharing nothing, or on Windows for writing, makes every take wait for it and, after 30 seconds, throw a<br/>
/// <see cref="TimeoutException"/>.</remarks>
public partial interface IProcessLockFamily
{
   //review-naming: IProcessLockFamily, for the process locks named within one folder.
   //review-naming: IProcessLockFamily.New, the factory, as IProcessLock.New is named.
   //review-naming: LockNamed and its parameter lockName, for one lock of the family.

   ///<summary>The family of the process locks named within <paramref name="folder"/>, which must exist: every family made over that folder, in any<br/>
   /// process on the machine, is the same family.</summary>
   public static IProcessLockFamily New(DirectoryInfo folder) => new ProcessLockFamily(folder);

   ///<summary>The lock named <paramref name="lockName"/>, any string that isn't blank: every <see cref="IProcessLock"/> of the same name, of a family<br/>
   /// made over the same folder, is the same lock.</summary>
   ///<remarks>A take of it that gives up, and its <see cref="IProcessLock.FindLastHolderDescription"/>, describe its last holder as for any<br/>
   /// <see cref="IProcessLock"/>. Its release deletes the description with the lock's file, so of a free lock that description is usually null.</remarks>
   IProcessLock LockNamed(string lockName);
}
