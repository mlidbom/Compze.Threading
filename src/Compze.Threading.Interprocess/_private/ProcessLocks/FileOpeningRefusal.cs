namespace Compze.Threading.Interprocess._private.ProcessLocks;

///<summary>The <see cref="IOException"/>s with which .NET refuses to open, or to lock, a file that another holder holds in a way that keeps this<br/>
/// opening out: told apart from every other failure, which is no refusal but an error.</summary>
static class FileOpeningRefusal
{
   ///<summary>The <see cref="Exception.HResult"/> of a Windows opening refused by another handle's sharing: <c>ERROR_SHARING_VIOLATION</c>.</summary>
   internal const int WindowsSharingViolation = unchecked((int)0x80070020);

   ///<summary>The <see cref="Exception.HResult"/> of a Windows lock of bytes that another handle has locked: <c>ERROR_LOCK_VIOLATION</c>.</summary>
   internal const int WindowsLockViolation = unchecked((int)0x80070021);

   ///<summary>The <see cref="Exception.HResult"/> of a Unix opening whose <c>flock</c> another holder's lock keeps out: the errno<br/>
   /// <c>EWOULDBLOCK</c>, which is 11 on Linux, and 35 on macOS and the BSDs.</summary>
   internal static readonly int UnixWouldBlock = OperatingSystem.IsLinux() ? 11 : 35;

   ///<summary>True if <paramref name="exception"/> refused an opening because another holder has the file open with sharing that keeps it out:<br/>
   /// on Windows a sharing violation, on Unix a conflicting <c>flock</c>, which .NET takes as it opens a file.</summary>
   internal static bool IsBySharing(IOException exception) =>
      exception.HResult == (OperatingSystem.IsWindows() ? WindowsSharingViolation : UnixWouldBlock);
}
