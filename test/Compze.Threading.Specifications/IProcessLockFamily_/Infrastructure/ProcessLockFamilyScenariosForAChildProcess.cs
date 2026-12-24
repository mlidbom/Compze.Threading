using Compze.Internals.Contracts.Exceptions;
using Compze.Must;
using Compze.Threading.Interprocess;
using Compze.Threading.Specifications.IProcessLock_.Infrastructure;
using Compze.Threading.Tests.Infrastructure.XUnit;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.IProcessLockFamily_.Infrastructure;

///<summary>What the specifications of <see cref="IProcessLockFamily"/> have other processes do with a family, through<br/>
/// <see cref="ExplicitTestInAChildProcess"/>. Each is explicit, so that no ordinary test run runs it, and works in the folder its environment<br/>
/// variables name.</summary>
public class ProcessLockFamilyScenariosForAChildProcess
{
   internal const string FolderVariable = "COMPZE_PROCESS_LOCK_FAMILY_SPECIFICATIONS_FOLDER";
   internal const string LockNameVariable = "COMPZE_PROCESS_LOCK_FAMILY_SPECIFICATIONS_LOCK_NAME";

   ///<summary>What the child process holds a lock for, which those who wait for it are told.</summary>
   internal const string ChildProcessPurpose = "a specification that has another process hold a lock of the family";

   ///<summary>Holds the lock until the process is killed, which it would be long before the end of its wait.</summary>
   [XF(Explicit = true)] public async Task take_the_lock_and_hold_it_until_killed()
   {
      using var hold = await TheLock().TakeAsync(ChildProcessPurpose, WaitTimeout.Seconds(30), TestContext.Current.CancellationToken);
      await AnotherProcessTakingTheLock.SignalReadyAsync(TestContext.Current.CancellationToken);
      await Task.Delay(TimeSpan.FromMinutes(5), TestContext.Current.CancellationToken);
   }

   [XF(Explicit = true)] public void take_the_lock_and_release_it()
   {
      using var hold = TheLock().TryTake(ChildProcessPurpose, WaitTimeout.Zero);
      hold.Must().NotBeNull();
   }

   [XF(Explicit = true)] public Task take_and_release_locks_of_the_family_over_and_over_counting_their_holders() =>
      LocksOfTheFamilyTakenOverAndOver.TakeAndReleaseThemCountingTheirHoldersAsync(TheFamily(), TestContext.Current.CancellationToken);

   [XF(Explicit = true)] public void taking_the_lock_throws_a_StateAssertionFailedException() =>
      Invoking(() => TheLock().TryTake("a specification that a family whose lock files keep no one out is refused", WaitTimeout.Zero)).Must().Throw<StateAssertionFailedException>();

   static IProcessLock TheLock() => TheFamily().CreateLock(Variable(LockNameVariable));

   static IProcessLockFamily TheFamily() => IProcessLockFamily.New(new DirectoryInfo(Variable(FolderVariable)));

   static string Variable(string name) => Environment.GetEnvironmentVariable(name)
                                       ?? throw new InvalidOperationException($"The environment variable {name} isn't set: only a specification of IProcessLockFamily runs this scenario, in a process of its own.");
}
