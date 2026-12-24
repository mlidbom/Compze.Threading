using Compze.Internals.Contracts;
using Compze.Threading.Interprocess;
using Compze.Threading.Interprocess.ResourceAccess;
using JetBrains.Annotations;

namespace Compze.Threading.Specifications.IProcessLockFamily_.Infrastructure;

///<summary>A few lock names of a family, taken and released over and over by several threads of a process, while an interprocess object counts<br/>
/// each lock name's holders, across every process that does the same: a lock that ever had two holders at once shows in<br/>
/// <see cref="HolderCounts.MostHoldersOfALockAtOnce"/>.</summary>
static class LocksOfTheFamilyTakenOverAndOver
{
   internal const string HolderCountsFileVariable = "COMPZE_PROCESS_LOCK_FAMILY_SPECIFICATIONS_HOLDER_COUNTS_FILE";

   static readonly string[] LockNames = ["first", "second", "third"];
   const int ThreadsPerProcess = 3;
   const int TakesPerThread = 30;

   internal static IInterprocessObject<HolderCounts> HolderCountsIn(FileInfo file) =>
      IInterprocessObject.NewGlobal(file, IInterprocessObjectSerializer.Json<HolderCounts>(), () => new HolderCounts(), maxBytes: 4096);

   internal static async Task TakeAndReleaseThemCountingTheirHoldersAsync(IProcessLockFamily family, CancellationToken cancellationToken)
   {
      using var holderCounts = HolderCountsIn(new FileInfo(Environment.GetEnvironmentVariable(HolderCountsFileVariable)._assert().NotNull()));
      await Task.WhenAll(Enumerable.Range(0, ThreadsPerProcess).Select(thread => Task.Run(() => TakeAndReleaseThemAsync(thread, family, holderCounts, cancellationToken), cancellationToken)));
   }

   ///<summary>Each thread takes the lock names in turn, starting from a name of its own, and holds every other one for a millisecond.</summary>
   static async Task TakeAndReleaseThemAsync(int thread, IProcessLockFamily family, IInterprocessObject<HolderCounts> holderCounts, CancellationToken cancellationToken)
   {
      for(var take = 0; take < TakesPerThread; take++)
      {
         var lockName = LockNames[(thread + take) % LockNames.Length];
         using var hold = await family.CreateLock(lockName).TakeAsync("a specification that takes and releases locks of the family over and over", WaitTimeout.Seconds(60), cancellationToken);
         holderCounts.Update(it => it.OneMoreHolderOf(lockName));
         await Task.Delay(take % 2, cancellationToken);
         holderCounts.Update(it => it.OneHolderLessOf(lockName));
      }
   }

   ///<summary>How many holders each lock name has now, and the most a lock ever had at once, as the holders count themselves.</summary>
   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public class HolderCounts
   {
      public Dictionary<string, int> HoldersNow { get; set; } = [];
      public int MostHoldersOfALockAtOnce { get; set; }

      internal void OneMoreHolderOf(string lockName)
      {
         HoldersNow[lockName] = HoldersNow.GetValueOrDefault(lockName) + 1;
         MostHoldersOfALockAtOnce = Math.Max(MostHoldersOfALockAtOnce, HoldersNow[lockName]);
      }

      internal void OneHolderLessOf(string lockName) => HoldersNow[lockName]--;
   }
}
