using System.Diagnostics;
using Compze.Must;
using Compze.Threading.Specifications.IProcessLockFamily_.Infrastructure;
using Compze.Threading.Tests.Infrastructure.FileSystem;
using Compze.Threading.Tests.Infrastructure.XUnit;
using Compze.xUnitBDD;

namespace Compze.Threading.Specifications.IProcessLockFamily_;

///<summary>Three processes, with three threads each, take and release three lock names of the family over and over, deleting the lock's files at<br/>
/// each release that can, while this process takes and releases a lock name of its own, which no one else takes.</summary>
public class When_processes_take_and_release_locks_of_the_family_over_and_over : ProcessLockFamilySpecification
{
   const int Processes = 3;

   readonly TemporaryDirectory _holderCountsFolder = new();
   int _mostHoldersOfALockAtOnce;
   readonly List<string> _takesOfAFreeLockNameThatReturnedNull = [];

   FileInfo HolderCountsFile => _holderCountsFolder.File("holder-counts.mmf");

   protected override async Task InitializeAsyncInternal()
   {
      await base.InitializeAsyncInternal();
      var processes = Enumerable.Range(0, Processes)
                                .Select(_ => ExplicitTestInAChildProcess.Start(typeof(ProcessLockFamilyScenariosForAChildProcess),
                                                                               nameof(ProcessLockFamilyScenariosForAChildProcess.take_and_release_locks_of_the_family_over_and_over_counting_their_holders),
                                                                               new Dictionary<string, string>
                                                                               {
                                                                                  [ProcessLockFamilyScenariosForAChildProcess.FolderVariable] = FamilyFolder.FullName,
                                                                                  [LocksOfTheFamilyTakenOverAndOver.HolderCountsFileVariable] = HolderCountsFile.FullName
                                                                               }))
                                .ToList();
      try
      {
         TakeAndReleaseAFreeLockNameUntilEveryProcessHasExited(processes);
         foreach(var output in await Task.WhenAll(processes.Select(it => it.OutputOnceItExitsAsync(Patience))))
            output.Must().Contain(ExplicitTestInAChildProcess.SummaryOfOnePassingTest);
      }
      finally
      {
         foreach(var process in processes) await process.DisposeAsync();
      }

      using var holderCounts = LocksOfTheFamilyTakenOverAndOver.HolderCountsIn(HolderCountsFile);
      _mostHoldersOfALockAtOnce = holderCounts.Read(it => it.MostHoldersOfALockAtOnce);
   }

   void TakeAndReleaseAFreeLockNameUntilEveryProcessHasExited(IReadOnlyList<ExplicitTestInAChildProcess> processes)
   {
      var freeLock = Family.CreateLock("a lock name no other process takes");
      var waited = Stopwatch.StartNew();
      while(!processes.All(it => it.HasExited) && waited.Elapsed < Patience)
      {
         using var hold = freeLock.TryTake("a specification that takes a free lock name while other processes take others", WaitTimeout.Zero);
         if(hold == null) _takesOfAFreeLockNameThatReturnedNull.Add($"returned {waited.Elapsed} into the takes");
         Thread.Sleep(1); //Leaves the family's guard free for the other processes' deletions most of the time.
      }
   }

   protected override async Task DisposeAsyncInternal()
   {
      _holderCountsFolder.Dispose();
      await base.DisposeAsyncInternal();
   }

   [XF] public void no_lock_name_ever_had_two_holders_at_once() => _mostHoldersOfALockAtOnce.Must().Be(1);

   [XF] public void every_TryTake_with_a_WaitTimeout_of_zero_of_the_free_lock_name_returned_a_hold() => _takesOfAFreeLockNameThatReturnedNull.Must().BeEmpty();
}
