using System.Diagnostics;
using Compze.Must;
using Compze.Threading.Interprocess;
using Compze.Threading.Specifications.IProcessLock_.Infrastructure;
using Compze.Threading.Specifications.IProcessLockFamily_.Infrastructure;
using Compze.Threading.Tests.Infrastructure.XUnit;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.IProcessLockFamily_;

public class When_another_process_holds_a_lock_of_the_family : ProcessLockFamilySpecification
{
   AnotherProcessTakingTheLock? _otherProcess;

   AnotherProcessTakingTheLock OtherProcess => _otherProcess!;

   protected override async Task InitializeAsyncInternal()
   {
      await base.InitializeAsyncInternal();
      _otherProcess = await AnotherProcessTakingTheLock.StartAsync(typeof(ProcessLockFamilyScenariosForAChildProcess),
                                                                    nameof(ProcessLockFamilyScenariosForAChildProcess.take_the_lock_and_hold_it_until_killed),
                                                                    ScenarioVariables(LockName),
                                                                    Patience);
   }

   protected override async Task DisposeAsyncInternal()
   {
      if(_otherProcess != null) await _otherProcess.DisposeAsync(); //Null when it failed to start, which the failing specification reports.
      await base.DisposeAsyncInternal();
   }

   Dictionary<string, string> ScenarioVariables(string lockName) => new()
   {
      [ProcessLockFamilyScenariosForAChildProcess.FolderVariable] = FamilyFolder.FullName,
      [ProcessLockFamilyScenariosForAChildProcess.LockNameVariable] = lockName
   };

   [XF] public void a_TryTake_with_a_WaitTimeout_of_zero_of_the_lock_name_returns_null() =>
      Holding(Family.CreateLock(LockName).TryTake(Purpose, WaitTimeout.Zero)).Must().BeNull();

   [XF] public void a_TryTake_with_a_WaitTimeout_of_zero_of_another_lock_name_returns_a_hold() =>
      Holding(Family.CreateLock("another lock name").TryTake(Purpose, WaitTimeout.Zero)).Must().NotBeNull();

   [XF] public void a_Take_that_gives_up_says_what_the_other_process_holds_it_for() =>
      Invoking(() => Holding(Family.CreateLock(LockName).Take(Purpose, WaitTimeout.Milliseconds(100)))).Must().Throw<TimeoutException>()
                                                                                                      .Which.Message.Must().Contain(ProcessLockFamilyScenariosForAChildProcess.ChildProcessPurpose);

   [XF] public void a_Take_that_gives_up_names_the_other_process() =>
      Invoking(() => Holding(Family.CreateLock(LockName).Take(Purpose, WaitTimeout.Milliseconds(100)))).Must().Throw<TimeoutException>()
                                                                                                      .Which.Message.Must().Contain($"process {OtherProcess.ProcessId} (");

   public class and_the_other_process_is_killed : When_another_process_holds_a_lock_of_the_family
   {
      protected override async Task InitializeAsyncInternal()
      {
         await base.InitializeAsyncInternal();
         await OtherProcess.KillAsync();
      }

      //Windows can finish releasing a killed process's lock after the process has exited.
      [XF] public void a_TryTake_of_the_lock_name_returns_a_hold() => Holding(Family.CreateLock(LockName).TryTake(Purpose, WaitTimeout.Seconds(10))).Must().NotBeNull();

      public class and_another_process_takes_and_releases_another_lock_of_the_family : and_the_other_process_is_killed
      {
         protected override async Task InitializeAsyncInternal()
         {
            await base.InitializeAsyncInternal();
            //Windows can finish releasing a killed process's lock after the process has exited, and a process sweeps the family's folder at its
            //first take only: until the lock is released, each process's sweep leaves its files, so a new process takes the other lock.
            var waited = Stopwatch.StartNew();
            do
            {
               var output = await ExplicitTestInAChildProcess.RunAsync(typeof(ProcessLockFamilyScenariosForAChildProcess),
                                                                       nameof(ProcessLockFamilyScenariosForAChildProcess.take_the_lock_and_release_it),
                                                                       Patience,
                                                                       ScenarioVariables("another lock name"));
               output.Must().Contain(ExplicitTestInAChildProcess.SummaryOfOnePassingTest);
            } while(FilesInTheFamilysFolder().Count > 1 && waited.Elapsed < TimeSpan.FromSeconds(10));
         }

         [XF] public void the_folder_keeps_only_the_familys_guard() => FilesInTheFamilysFolder().Must().SequenceEqual(["family.guard"]);
      }
   }
}
