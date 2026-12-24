using Compze.Internals.Contracts.Exceptions;
using Compze.Must;
using Compze.Threading.Tests.Infrastructure.XUnit;
using Compze.Threading.Interprocess;
using Compze.Threading.Specifications.IProcessLockFamily_.Infrastructure;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.IProcessLock_.Infrastructure;

///<summary>What the specifications of <see cref="IProcessLock"/> have another process do with the lock, through <see cref="ExplicitTestInAChildProcess"/>.<br/>
/// Each is explicit, so that no ordinary test run runs it, and takes the lock its environment variables name.</summary>
public class ProcessLockScenariosForAChildProcess
{
   internal const string LockFileVariable = "COMPZE_PROCESS_LOCK_SPECIFICATIONS_LOCK_FILE";
   internal const string OrderFileVariable = "COMPZE_PROCESS_LOCK_SPECIFICATIONS_ORDER_FILE";

   ///<summary>What the child process holds the lock for, which those who wait for it are told.</summary>
   internal const string ChildProcessPurpose = "a specification that has another process hold it until it is killed";

   ///<summary>Holds the lock until the process is killed, which it would be long before the end of its wait.</summary>
   [XF(Explicit = true)] public async Task take_the_lock_and_hold_it_until_killed()
   {
      using var hold = await TheLock().TakeAsync(ChildProcessPurpose, WaitTimeout.Seconds(30), TestContext.Current.CancellationToken);
      await AnotherProcessTakingTheLock.SignalReadyAsync(TestContext.Current.CancellationToken);
      await Task.Delay(TimeSpan.FromMinutes(5), TestContext.Current.CancellationToken);
   }

   [XF(Explicit = true)] public async Task wait_and_record_the_process_id_while_holding_the_lock()
   {
      var cancellation = TestContext.Current.CancellationToken;
      var waiting = TheLock().TakeAsync("recording the order of the holders", WaitTimeout.Seconds(60), cancellation);
      await AnotherProcessTakingTheLock.SignalReadyAsync(cancellation);
      using var hold = await waiting;
      await File.AppendAllTextAsync(Variable(OrderFileVariable), $"{Environment.ProcessId}\n", cancellation);
   }

   [XF(Explicit = true)] public async Task time_out_and_stay_alive()
   {
      var cancellation = TestContext.Current.CancellationToken;
      using var hold = await TheLock().TryTakeAsync("waiting until timeout", WaitTimeout.Milliseconds(150), cancellation);
      hold.Must().BeNull();
      await AnotherProcessTakingTheLock.SignalReadyAsync(cancellation);
      await Task.Delay(TimeSpan.FromMinutes(5), cancellation);
   }

   [XF(Explicit = true)] public void taking_the_lock_throws_a_StateAssertionFailedException() =>
      Invoking(() => TheLock().TryTake("a specification that a lock file that keeps no one out is refused", WaitTimeout.Zero)).Must().Throw<StateAssertionFailedException>();

   static IProcessLock TheLock() =>
      Environment.GetEnvironmentVariable(ProcessLockFamilyScenariosForAChildProcess.FolderVariable) is {} folder
         ? IProcessLockFamily.New(new DirectoryInfo(folder)).CreateLock(Variable(ProcessLockFamilyScenariosForAChildProcess.LockNameVariable))
         : IProcessLock.New(new FileInfo(Variable(LockFileVariable)));

   static string Variable(string name) => Environment.GetEnvironmentVariable(name)
                                       ?? throw new InvalidOperationException($"The environment variable {name} isn't set: only a specification of IProcessLock runs this scenario, in a process of its own.");
}
