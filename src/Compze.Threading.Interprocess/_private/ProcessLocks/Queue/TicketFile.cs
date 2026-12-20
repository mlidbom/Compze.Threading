using Microsoft.Win32.SafeHandles;

namespace Compze.Threading.Interprocess._private.ProcessLocks.Queue;

///<summary>A separate opening of a process lock file for one waiter. Its byte locks exclude even another opening in this<br/>
/// process and last until explicitly unlocked or every copy of the handle is closed.</summary>
abstract class TicketFile : IDisposable
{
   protected abstract SafeFileHandle Handle { get; }

   internal static TicketFile? TryOpen(string path)
   {
      if(OperatingSystem.IsLinux()) return new LinuxTicketFile(path);
      if(OperatingSystem.IsWindows()) return WindowsTicketFile.TryOpenForReading(path);
      throw new PlatformNotSupportedException();
   }

   internal abstract bool TryLock(long start, long length);
   internal abstract void Unlock(long start, long length);

   internal bool IsFree(long start, long end)
   {
      if(!TryLock(start, end - start)) return false;
      Unlock(start, end - start);
      return true;
   }

   public void Dispose()
   {
      Handle.Dispose();
      GC.SuppressFinalize(this);
   }
}
