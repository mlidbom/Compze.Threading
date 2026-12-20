using Compze.Must;
using Compze.Threading.Interprocess;
using Compze.Threading.Specifications.IProcessLock_.Infrastructure;
using Compze.Threading.Specifications.IProcessLockFamily_.Infrastructure;
using Compze.xUnitBDD;

namespace Compze.Threading.Specifications.IProcessLock_;

public class When_processes_wait_for_the_same_lock : ProcessLockSpecification
{
   public static bool HasOrderedWaits => OperatingSystem.IsWindows() || OperatingSystem.IsLinux();
   const string OrderedWaits = "Process locks serve waiters in order on Windows and Linux.";

   [XF(Skip = OrderedWaits, SkipUnless = nameof(HasOrderedWaits))]
   public Task the_survivors_take_it_in_order_after_a_waiter_times_out_and_another_is_killed() =>
      AssertOrderAsync(Lock, new Dictionary<string, string> { [ProcessLockScenariosForAChildProcess.LockFileVariable] = LockFile.FullName });

   [XF(Skip = OrderedWaits, SkipUnless = nameof(HasOrderedWaits))]
   public async Task a_family_preserves_the_order_across_releases_then_deletes_the_locks_files()
   {
      var folder = LockDirectory.CreateSubdirectory("family");
      const string lockName = "one job";
      await AssertOrderAsync(IProcessLockFamily.New(folder).CreateLock(lockName), new Dictionary<string, string>
      {
         [ProcessLockFamilyScenariosForAChildProcess.FolderVariable] = folder.FullName,
         [ProcessLockFamilyScenariosForAChildProcess.LockNameVariable] = lockName
      });
      folder.GetFiles().Select(it => it.Name).Must().SequenceEqual(["family.guard"]);
   }

   ///<summary>Each process signals after starting its wait. The timed-out process stays alive so only leaving the line<br/>
   /// can free its place. The last process joins after a gap opens ahead of two live waiters.</summary>
   async Task AssertOrderAsync(IProcessLock processLock, Dictionary<string, string> variables)
   {
      var orderFile = Path.Combine(LockDirectory.FullName, "order.txt");
      variables[ProcessLockScenariosForAChildProcess.OrderFileVariable] = orderFile;

      var hold = Holding(await processLock.TakeAsync(Purpose, WaitTimeout.Zero))!;
      await using var timedOut = await StartAsync(nameof(ProcessLockScenariosForAChildProcess.time_out_and_stay_alive));
      await using var killed = await StartAsync();
      await using var first = await StartAsync();
      await using var second = await StartAsync();
      await killed.KillAsync();
      await using var last = await StartAsync();
      hold.Dispose();

      await Task.WhenAll(first.AssertPassedAsync(Patience), second.AssertPassedAsync(Patience), last.AssertPassedAsync(Patience));
      (await File.ReadAllLinesAsync(orderFile)).Must().SequenceEqual([$"{first.ProcessId}", $"{second.ProcessId}", $"{last.ProcessId}"]);

      Task<AnotherProcessTakingTheLock> StartAsync(string scenario = nameof(ProcessLockScenariosForAChildProcess.wait_and_record_the_process_id_while_holding_the_lock)) =>
         AnotherProcessTakingTheLock.StartAsync(typeof(ProcessLockScenariosForAChildProcess), scenario, variables, Patience);
   }
}
