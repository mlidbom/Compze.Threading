using System.IO.Pipes;
using Compze.Must;
using Compze.Threading.Tests.Infrastructure.XUnit;
using Compze.Threading.Interprocess;

namespace Compze.Threading.Specifications.IProcessLock_.Infrastructure;

///<summary>A child process that signals when it reaches the point its specification needs, such as having begun to wait<br/>
/// for the lock. Disposing it kills the process if it is still running.</summary>
sealed class AnotherProcessTakingTheLock : IAsyncDisposable
{
   const string ReadyPipeVariable = "COMPZE_PROCESS_LOCK_SPECIFICATIONS_READY_PIPE";

   readonly ExplicitTestInAChildProcess _process;

   AnotherProcessTakingTheLock(ExplicitTestInAChildProcess process) => _process = process;

   ///<summary>Starts the process, and returns once it holds the <see cref="IProcessLock"/> over <paramref name="lockFile"/>.</summary>
   internal static Task<AnotherProcessTakingTheLock> StartAsync(FileInfo lockFile, TimeSpan patience) =>
      StartAsync(typeof(ProcessLockScenariosForAChildProcess),
                 nameof(ProcessLockScenariosForAChildProcess.take_the_lock_and_hold_it_until_killed),
                 new Dictionary<string, string> { [ProcessLockScenariosForAChildProcess.LockFileVariable] = lockFile.FullName },
                 patience);

   ///<summary>Starts <paramref name="scenario"/> of <paramref name="scenarios"/> in a process of its own, with <paramref name="environmentVariables"/>,<br/>
   /// and returns once it calls <see cref="SignalReadyAsync"/>.</summary>
   internal static async Task<AnotherProcessTakingTheLock> StartAsync(Type scenarios, string scenario, IReadOnlyDictionary<string, string> environmentVariables, TimeSpan patience)
   {
      var pipeName = Guid.NewGuid().ToString("N");
      var process = ExplicitTestInAChildProcess.Start(scenarios, scenario, new Dictionary<string, string>(environmentVariables) { [ReadyPipeVariable] = pipeName });
      var otherProcess = new AnotherProcessTakingTheLock(process);
      try
      {
         await using var readyPipe = new NamedPipeServerStream(pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
         await otherProcess.AwaitReadyAsync(readyPipe, patience);
      }
      catch //Cleanup, not handling: a process that never signalled must not outlive the specification.
      {
         await otherProcess.DisposeAsync();
         throw;
      }
      return otherProcess;
   }

   ///<summary>For the scenario, in the child process: lets the specification that started it continue.</summary>
   internal static async Task SignalReadyAsync(CancellationToken cancellationToken)
   {
      var pipeName = Environment.GetEnvironmentVariable(ReadyPipeVariable)
                  ?? throw new InvalidOperationException($"The environment variable {ReadyPipeVariable} isn't set: only a specification that starts it as {nameof(AnotherProcessTakingTheLock)} runs this scenario.");
      await using var readyPipe = new NamedPipeClientStream(".", pipeName, PipeDirection.Out, PipeOptions.Asynchronous);
      await readyPipe.ConnectAsync(TimeSpan.FromSeconds(30), cancellationToken);
   }

   internal int ProcessId => _process.ProcessId;

   ///<summary>Kills the process, and returns once it has exited.</summary>
   internal Task KillAsync() => _process.KillAsync();

   internal async Task AssertPassedAsync(TimeSpan patience) =>
      (await _process.OutputOnceItExitsAsync(patience)).Must().Contain(ExplicitTestInAChildProcess.SummaryOfOnePassingTest);

   async Task AwaitReadyAsync(NamedPipeServerStream readyPipe, TimeSpan patience)
   {
      using var timeout = new CancellationTokenSource(patience);
      var connected = readyPipe.WaitForConnectionAsync(timeout.Token);
      if(await Task.WhenAny(connected, _process.WaitForExitAsync()) != connected)
         throw new InvalidOperationException($"The process exited before signalling:{Environment.NewLine}{await _process.OutputOnceItExitsAsync(patience)}");
      try
      {
         await connected;
      }
      catch(OperationCanceledException) when(timeout.IsCancellationRequested)
      {
         throw new TimeoutException($"The process didn't signal within {patience}:{Environment.NewLine}{await _process.KillAndReadTheOutputAsync()}");
      }
   }

   public ValueTask DisposeAsync() => _process.DisposeAsync();
}
