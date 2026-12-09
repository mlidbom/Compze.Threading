using System.IO.Pipes;
using Compze.Utilities.Tests.Infrastructure.XUnit;
using Compze.Threading.Interprocess;

namespace Compze.Threading.Specifications.IProcessLock_.Infrastructure;

///<summary>Another process, holding a lock between processes until it is killed: an explicit scenario, such as<br/>
/// <see cref="ProcessLockScenariosForAChildProcess.take_the_lock_and_hold_it_until_killed"/>, in a process of its own, which tells the<br/>
/// specification it holds the lock by <see cref="SayItHoldsTheLockAsync"/>. Disposing it kills the process.</summary>
sealed class AnotherProcessHoldingTheLock : IAsyncDisposable
{
   ///<summary>The pipe that the scenario connects to once it holds the lock.</summary>
   const string HoldingPipeVariable = "COMPZE_PROCESS_LOCK_SPECIFICATIONS_HOLDING_PIPE";

   readonly ExplicitTestInAChildProcess _process;

   AnotherProcessHoldingTheLock(ExplicitTestInAChildProcess process) => _process = process;

   ///<summary>Starts the process, and returns once it holds the <see cref="IProcessLock"/> over <paramref name="lockFile"/>.</summary>
   internal static Task<AnotherProcessHoldingTheLock> StartAsync(FileInfo lockFile, TimeSpan patience) =>
      StartAsync(typeof(ProcessLockScenariosForAChildProcess),
                 nameof(ProcessLockScenariosForAChildProcess.take_the_lock_and_hold_it_until_killed),
                 new Dictionary<string, string> { [ProcessLockScenariosForAChildProcess.LockFileVariable] = lockFile.FullName },
                 patience);

   ///<summary>Starts <paramref name="scenario"/> of <paramref name="scenarios"/> in a process of its own, with <paramref name="environmentVariables"/>,<br/>
   /// and returns once it says it holds its lock.</summary>
   internal static async Task<AnotherProcessHoldingTheLock> StartAsync(Type scenarios, string scenario, IReadOnlyDictionary<string, string> environmentVariables, TimeSpan patience)
   {
      var pipeName = Guid.NewGuid().ToString("N");
      var process = ExplicitTestInAChildProcess.Start(scenarios, scenario, new Dictionary<string, string>(environmentVariables) { [HoldingPipeVariable] = pipeName });
      var otherProcess = new AnotherProcessHoldingTheLock(process);
      try
      {
         await using var holdingPipe = new NamedPipeServerStream(pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
         await otherProcess.AwaitItHoldingTheLockAsync(holdingPipe, patience);
      }
      catch //Cleanup, not handling: a process that never came to hold the lock must not outlive the specification.
      {
         await otherProcess.DisposeAsync();
         throw;
      }
      return otherProcess;
   }

   ///<summary>For the scenario, in the child process: tells the specification that started it that it holds the lock.</summary>
   internal static async Task SayItHoldsTheLockAsync(CancellationToken cancellationToken)
   {
      var pipeName = Environment.GetEnvironmentVariable(HoldingPipeVariable)
                  ?? throw new InvalidOperationException($"The environment variable {HoldingPipeVariable} isn't set: only a specification that starts it as {nameof(AnotherProcessHoldingTheLock)} runs this scenario.");
      await using var holdingPipe = new NamedPipeClientStream(".", pipeName, PipeDirection.Out, PipeOptions.Asynchronous);
      await holdingPipe.ConnectAsync(TimeSpan.FromSeconds(30), cancellationToken);
   }

   internal int ProcessId => _process.ProcessId;

   ///<summary>Kills the process, and returns once it has exited.</summary>
   internal Task KillAsync() => _process.KillAsync();

   async Task AwaitItHoldingTheLockAsync(NamedPipeServerStream holdingPipe, TimeSpan patience)
   {
      using var timeout = new CancellationTokenSource(patience);
      var connected = holdingPipe.WaitForConnectionAsync(timeout.Token);
      if(await Task.WhenAny(connected, _process.WaitForExitAsync()) != connected)
         throw new InvalidOperationException($"The process that was to hold the lock exited:{Environment.NewLine}{await _process.OutputOnceItExitsAsync(patience)}");
      try
      {
         await connected;
      }
      catch(OperationCanceledException) when(timeout.IsCancellationRequested)
      {
         throw new TimeoutException($"The process that was to hold the lock didn't take it within {patience}:{Environment.NewLine}{await _process.KillAndReadTheOutputAsync()}");
      }
   }

   public ValueTask DisposeAsync() => _process.DisposeAsync();
}
