using Compze.Internals.Contracts;

namespace Compze.Threading.Interprocess._private.ProcessLocks;

///<summary>The assertions on the arguments of what is made of lock files, such as an <see cref="IProcessLock"/> or an <see cref="IProcessLockFamily"/>:<br/>
/// its file or folder, the lock name of a family's lock, and the purpose a take gives. <c>kind</c> names what is made, such as "process lock", in<br/>
/// what an assertion that fails says.</summary>
static class ProcessLockArguments
{
   internal static void AssertTheFolderExists(FileInfo file, string kind) =>
      Argument.Assert(Directory.Exists(file.DirectoryName), () => $"The folder of the {kind} {file.FullName} must exist.");

   internal static void AssertTheFolderExists(DirectoryInfo folder, string kind) =>
      Argument.Assert(Directory.Exists(folder.FullName), () => $"The folder of a {kind}, {folder.FullName}, must exist.");

   internal static void AssertIsALockName(string lockName) =>
      Argument.Assert(!string.IsNullOrWhiteSpace(lockName), () => "A lock of a process lock family is named by a lock name that isn't blank.");

   internal static void AssertIsAPurpose(string purpose, string kind) =>
      Argument.Assert(!string.IsNullOrWhiteSpace(purpose), () => $"Taking a {kind} takes a purpose: what it is to be held for, to those who wait for it meanwhile.");
}
