using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace Compze.Threading.Interprocess._private.ProcessLocks.Queue;

///<summary>Opens for reading even while an earlier version holds the file for writing. Probing a busy range is routine<br/>
/// for every waiter after the first, so use <see cref="LockFile"/> directly to avoid an exception on every poll.</summary>
[SupportedOSPlatform("windows")]
sealed partial class WindowsTicketFile : TicketFile
{
   WindowsTicketFile(string path) => Handle = File.OpenHandle(path, FileMode.OpenOrCreate, FileAccess.Read, FileShare.ReadWrite);

   protected override SafeFileHandle Handle { get; }

   internal static WindowsTicketFile? TryOpenForReading(string path)
   {
      try
      {
         return new WindowsTicketFile(path);
      }
      catch(IOException exception) when(exception.HResult == FileOpeningRefusal.WindowsSharingViolation)
      {
         return null;
      }
   }

   internal override bool TryLock(long start, long length)
   {
      if(LockFile(Handle, (uint)start, (uint)(start >> 32), (uint)length, (uint)(length >> 32))) return true;
      const int lockViolation = 33;
      if(Marshal.GetLastPInvokeError() == lockViolation) return false;
      throw new Win32Exception();
   }

   internal override void Unlock(long start, long length)
   {
      if(!UnlockFile(Handle, (uint)start, (uint)(start >> 32), (uint)length, (uint)(length >> 32))) throw new Win32Exception();
   }

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool LockFile(SafeFileHandle file, uint offsetLow, uint offsetHigh, uint lengthLow, uint lengthHigh);

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool UnlockFile(SafeFileHandle file, uint offsetLow, uint offsetHigh, uint lengthLow, uint lengthHigh);
}
