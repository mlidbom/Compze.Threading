using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace Compze.Threading.Interprocess._private.ProcessLocks.Queue;

///<summary>Linux open file description locks belong to the handle. The process locks used by <see cref="FileStream.Lock"/><br/>
/// would let two waiters in one process take the same number, and closing either handle would release both tickets.<br/>
/// Open directly so .NET does not take a <c>flock</c>, which is how the holder keeps other holders out.</summary>
[SupportedOSPlatform("linux")]
sealed partial class LinuxTicketFile(string path) : TicketFile
{
   protected override SafeFileHandle Handle { get; } = OpenForTickets(path);

   const int Interrupted = 4;
   const int WouldBlock = 11;
   const int SetOpenFileDescriptionLock = 37;
   const short WriteLock = 1;
   const short ReleaseLock = 2;

   static SafeFileHandle OpenForTickets(string path)
   {
      const int readWrite = 2;
      const int create = 0x40;
      const int closeOnExec = 0x80000;
      const int readWriteBeforeUmask = 0x1B6; //0666
      while(true)
      {
         var handle = Open(path, readWrite | create | closeOnExec, readWriteBeforeUmask);
         if(!handle.IsInvalid) return handle;
         var error = Marshal.GetLastPInvokeError();
         handle.Dispose();
         if(error != Interrupted) throw new IOException($"Could not open {path} for process lock tickets.", new Win32Exception(error));
      }
   }

   internal override bool TryLock(long start, long length) => SetLock(WriteLock, start, length);

   internal override void Unlock(long start, long length) => SetLock(ReleaseLock, start, length);

   bool SetLock(short type, long start, long length)
   {
      var range = new FileLock { Type = type, Start = start, Length = length };
      while(true)
      {
         if(FileControl(Handle, SetOpenFileDescriptionLock, ref range) == 0) return true;
         var error = Marshal.GetLastPInvokeError();
         if(error == WouldBlock && type == WriteLock) return false;
         if(error != Interrupted) throw new IOException("Could not set a process lock ticket. The file system must support Linux open file description locks.", new Win32Exception(error));
      }
   }

   ///<summary>Linux <c>struct flock</c>, relative to the beginning of the file, with zero process id as required by <c>F_OFD_SETLK</c>.</summary>
   [StructLayout(LayoutKind.Sequential)]
   struct FileLock
   {
      internal short Type;
      internal short Whence;
      internal long Start;
      internal long Length;
      internal int ProcessId;
   }

   [LibraryImport("libc", EntryPoint = "open", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
   private static partial SafeFileHandle Open(string path, int flags, int mode);

   [LibraryImport("libc", EntryPoint = "fcntl", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
   private static partial int FileControl(SafeFileHandle file, int command, ref FileLock range);
}
