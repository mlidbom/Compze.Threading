namespace Compze.Threading.Interprocess;

///<summary>The process locks named within one folder: <see cref="LockNamed"/> returns the <see cref="IProcessLock"/> of a lock name, taken and<br/>
/// released as any other. Every family made over the same folder, in any process on the machine, is the same family: one lock name is one lock.<br/>
/// For locks named after what comes and goes, such as one per job or per tenant: the family deletes a lock's files once it is released, which<br/>
/// <see cref="IProcessLock.New"/> can't, as each of its locks is a file kept for good.</summary>
///<remarks>A lock name is any string that isn't blank, compared ordinally, so "A" and "a" are two locks on every operating system. Different names<br/>
/// never wait for each other: a take of a free name holds it at once, whatever the family's other locks do, even with <see cref="WaitTimeout.Zero"/>.<br/>
/// A family holds nothing open between takes, so it isn't disposable.</remarks>
///<remarks>The folder must exist, and is the family's alone: nothing else may create, delete or open files in it, and nothing may clean it of files in<br/>
/// use. Who can take its locks is who can write files in it. Each lock name in use has a lock file there, named after a hash of the name, beside<br/>
/// the files its holder describes itself in. A release deletes them, unless another lock of the family is being taken at that instant, or, on<br/>
/// Windows, something has the lock's file open, and the first take of a lock of the folder in each process deletes those of every free lock that<br/>
/// it can: what such releases, and holders that died, left. So once<br/>
/// every lock is released, the folder soon keeps only the family's guard, <c>family.guard</c>, which every take holds for an instant, and which the<br/>
/// family never deletes. Processes built against different versions of Compze.Threading.Interprocess share these files, so they are a format kept<br/>
/// across versions.</remarks>
///<remarks>The guard is what makes deleting a lock's files safe. Whatever opens them holds the guard shared, and a deletion holds it exclusively,<br/>
/// as the holder of that lock, so no one has a lock's file open, nor is opening it, while it is deleted: on Unix a holder of a deleted file would keep<br/>
/// out no one who creates the file anew. A deletion never waits for the guard: one that finds it held leaves the files for later. A take waits for<br/>
/// a deletion, which holds the guard for a fraction of a millisecond, and doesn't count that against its <see cref="WaitTimeout"/>.</remarks>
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
   ///<remarks>A take of it that gives up, and its <see cref="IProcessLock.LastHoldersDescription"/>, name its holder as for any<br/>
   /// <see cref="IProcessLock"/>. Its release deletes the description with the lock's file, so of a free lock that description is usually null.</remarks>
   IProcessLock LockNamed(string lockName);
}
