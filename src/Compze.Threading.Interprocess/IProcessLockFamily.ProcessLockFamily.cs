using Compze.Threading.Interprocess._private.ProcessLockFamilies;
using Compze.Threading.Interprocess._private.ProcessLocks;

namespace Compze.Threading.Interprocess;

public partial interface IProcessLockFamily
{
   private sealed class ProcessLockFamily : IProcessLockFamily
   {
      readonly ProcessLockFamilyFolder _folder;

      internal ProcessLockFamily(DirectoryInfo folder)
      {
         ProcessLockArguments.AssertTheFolderExists(folder, "process lock family");
         _folder = new ProcessLockFamilyFolder(folder);
      }

      public IProcessLock CreateLock(string lockName)
      {
         ProcessLockArguments.AssertIsALockName(lockName);
         return new ProcessLockOfAFamily(_folder, lockName);
      }
   }
}
