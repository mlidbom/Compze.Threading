using System.Diagnostics;

namespace Compze.Threading.Specifications.IProcessLock_.Infrastructure;

///<summary>Threads of this process that start a process that exits at once, over and over, until disposed. On Linux a process just started<br/>
/// holds a copy of every file handle this process has open, until it runs its program: a lock that a handle's close alone releases stays held<br/>
/// meanwhile.</summary>
sealed class ProcessesStartedOverAndOver : IDisposable
{
   readonly CancellationTokenSource _stop = new();
   readonly ManualResetEventSlim _firstProcessStarted = new();
   readonly List<Thread> _threads;

   ProcessesStartedOverAndOver(int threads)
   {
      _threads = [..Enumerable.Range(0, threads).Select(_ => new Thread(StartProcessesUntilStopped))];
      _threads.ForEach(it => it.Start());
   }

   ///<summary>Starts <paramref name="threads"/> threads that start processes, and returns once the first process has started.</summary>
   internal static ProcessesStartedOverAndOver OnThreads(int threads)
   {
      var processesStarted = new ProcessesStartedOverAndOver(threads);
      processesStarted._firstProcessStarted.Wait();
      return processesStarted;
   }

   void StartProcessesUntilStopped()
   {
      while(!_stop.IsCancellationRequested)
      {
         using var process = Process.Start(AProcessThatExitsAtOnce())!;
         _firstProcessStarted.Set();
         process.WaitForExit();
      }
   }

   static ProcessStartInfo AProcessThatExitsAtOnce() =>
      OperatingSystem.IsWindows()
         ? new ProcessStartInfo("cmd.exe", "/c exit") { UseShellExecute = false, CreateNoWindow = true }
         : new ProcessStartInfo("true") { UseShellExecute = false };

   public void Dispose()
   {
      _stop.Cancel();
      _threads.ForEach(it => it.Join());
      _stop.Dispose();
      _firstProcessStarted.Dispose();
   }
}
