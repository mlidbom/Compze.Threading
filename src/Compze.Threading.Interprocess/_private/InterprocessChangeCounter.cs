using System.IO.MemoryMappedFiles;
using System.Runtime.CompilerServices;
using Microsoft.Win32.SafeHandles;

namespace Compze.Threading.Interprocess._private;

class InterprocessChangeCounter : IDisposable
{
   const int CounterSize = sizeof(long);

   readonly SafeFileHandle _backingFile;
   readonly MemoryMappedFile _memoryMappedFile;
   readonly MemoryMappedViewAccessor _accessor;
   readonly unsafe long* _counterPointer;
   bool _disposed;

   public InterprocessChangeCounter(FileInfo backingFile)
   {
      _backingFile = OpenedToHoldTheCounter(backingFile);
      _memoryMappedFile = MemoryMappedFile.CreateFromFile(
         _backingFile,
         mapName: null,
         capacity: CounterSize,
         MemoryMappedFileAccess.ReadWrite,
         HandleInheritability.None,
         leaveOpen: true);

      _accessor = _memoryMappedFile.CreateViewAccessor(0, CounterSize, MemoryMappedFileAccess.ReadWrite);

      unsafe
      {
         //The point of this unsafe code is that it enables us to use Interlocked.* below, giving us atomic updates and reads without an interprocess mutex just for that.
         byte* pointer = null;
         _accessor.SafeMemoryMappedViewHandle.AcquirePointer(ref pointer);
         _counterPointer = (long*)(pointer + _accessor.PointerOffset);
      }
   }

   ///<summary>The handle of <paramref name="backingFile"/>, opened for every process to read and write, and created, or grown, to hold the counter.</summary>
   ///<remarks>A handle, not a <see cref="FileStream"/>: <see cref="MemoryMappedFile"/> disposes only the handle of a stream it is given, never the stream,<br/>
   /// so each counter left its stream to the finalizer.</remarks>
   static SafeFileHandle OpenedToHoldTheCounter(FileInfo backingFile)
   {
      var handle = File.OpenHandle(backingFile.FullName, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
      if(RandomAccess.GetLength(handle) < CounterSize)
         RandomAccess.SetLength(handle, CounterSize);
      return handle;
   }

   public unsafe void Increment()
   {
      ObjectDisposedException.ThrowIf(_disposed, this);
      Interlocked.Increment(ref Unsafe.AsRef<long>(_counterPointer));
   }

   public unsafe long Count
   {
      get
      {
         ObjectDisposedException.ThrowIf(_disposed, this);
         return Interlocked.Read(ref Unsafe.AsRef<long>(_counterPointer));
      }
   }

   public void Dispose()
   {
      if(_disposed) return;
      _disposed = true;
      _accessor.SafeMemoryMappedViewHandle.ReleasePointer();
      _accessor.Dispose();
      _memoryMappedFile.Dispose();
      _backingFile.Dispose();
   }
}
