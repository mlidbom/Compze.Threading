using Compze.Must;
using Compze.Threading.Interprocess;
using Compze.Threading.Specifications.IProcessLockFamily_.Infrastructure;
using Compze.Utilities.Tests.Infrastructure.XUnit;
using Compze.xUnitBDD;

namespace Compze.Threading.Specifications.IProcessLockFamily_;

///<summary>On Windows an ordinary reader can keep a lock's file open throughout a hand-over, as <see cref="IProcessLock"/> says, and no one can delete<br/>
/// a file that such a reader has open. Neither a release nor a take of a lock of the family fails on that: the free lock's file stays until a later<br/>
/// release of the lock, or a first-use-sweep, can delete it.</summary>
public class When_a_plain_Windows_reader_has_the_file_of_a_held_lock_of_the_family_open : ProcessLockFamilySpecification
{
   public static bool OnWindows => OperatingSystem.IsWindows();

   const string OnlyWindowsLetsAReaderOpenAHeldLocksFile = "Only on Windows can an ordinary reader open the file of a held lock: on Unix the holder's flock keeps it out.";

   readonly IProcessLockHold _hold;
   readonly FileStream _reader;

   public When_a_plain_Windows_reader_has_the_file_of_a_held_lock_of_the_family_open()
   {
      _hold = Holding(Family.LockNamed(LockName).Take(Purpose, WaitTimeout.Zero))!;
      _reader = File.OpenRead(FamilyFolder.GetFiles().Single(it => it.Extension == ".lock").FullName);
   }

   protected override async Task DisposeAsyncInternal()
   {
      await _reader.DisposeAsync(); //First, so that the holds the base releases can delete the lock's files.
      await base.DisposeAsyncInternal();
   }

   ///<summary>Has another process take the lock named <paramref name="lockName"/> of the family and release it: its first take sweeps the folder.</summary>
   async Task AnotherProcessTakesAndReleasesTheLockNamed(string lockName) =>
      (await ExplicitTestInAChildProcess.RunAsync(typeof(ProcessLockFamilyScenariosForAChildProcess),
                                                  nameof(ProcessLockFamilyScenariosForAChildProcess.take_the_lock_and_release_it),
                                                  Patience,
                                                  new Dictionary<string, string>
                                                  {
                                                     [ProcessLockFamilyScenariosForAChildProcess.FolderVariable] = FamilyFolder.FullName,
                                                     [ProcessLockFamilyScenariosForAChildProcess.LockNameVariable] = lockName
                                                  }))
     .Must().Contain(ExplicitTestInAChildProcess.SummaryOfOnePassingTest);

   [XF(Skip = OnlyWindowsLetsAReaderOpenAHeldLocksFile, SkipType = typeof(When_a_plain_Windows_reader_has_the_file_of_a_held_lock_of_the_family_open), SkipUnless = nameof(OnWindows))]
   public void the_lock_can_be_released() => _hold.Dispose();

   public class and_the_lock_is_released : When_a_plain_Windows_reader_has_the_file_of_a_held_lock_of_the_family_open
   {
      public and_the_lock_is_released() => _hold.Dispose();

      [XF(Skip = OnlyWindowsLetsAReaderOpenAHeldLocksFile, SkipType = typeof(When_a_plain_Windows_reader_has_the_file_of_a_held_lock_of_the_family_open), SkipUnless = nameof(OnWindows))]
      public void a_TryTake_with_a_WaitTimeout_of_zero_of_the_lock_name_returns_a_hold() =>
         Holding(AnotherInstanceOfTheFamily().LockNamed(LockName).TryTake(Purpose, WaitTimeout.Zero)).Must().NotBeNull();

      [XF(Skip = OnlyWindowsLetsAReaderOpenAHeldLocksFile, SkipType = typeof(When_a_plain_Windows_reader_has_the_file_of_a_held_lock_of_the_family_open), SkipUnless = nameof(OnWindows))]
      public Task another_process_whose_first_take_sweeps_the_folder_takes_and_releases_another_lock_of_the_family() =>
         AnotherProcessTakesAndReleasesTheLockNamed("another lock name");

      [XF(Skip = OnlyWindowsLetsAReaderOpenAHeldLocksFile, SkipType = typeof(When_a_plain_Windows_reader_has_the_file_of_a_held_lock_of_the_family_open), SkipUnless = nameof(OnWindows))]
      public Task another_process_whose_first_take_sweeps_the_folder_takes_and_releases_the_lock() =>
         AnotherProcessTakesAndReleasesTheLockNamed(LockName);

      public class and_the_reader_closes_the_file : and_the_lock_is_released
      {
         public and_the_reader_closes_the_file() => _reader.Dispose();

         public class and_another_process_whose_first_take_sweeps_the_folder_takes_and_releases_another_lock_of_the_family : and_the_reader_closes_the_file
         {
            protected override async Task InitializeAsyncInternal()
            {
               await base.InitializeAsyncInternal();
               await AnotherProcessTakesAndReleasesTheLockNamed("another lock name");
            }

            [XF(Skip = OnlyWindowsLetsAReaderOpenAHeldLocksFile, SkipType = typeof(When_a_plain_Windows_reader_has_the_file_of_a_held_lock_of_the_family_open), SkipUnless = nameof(OnWindows))]
            public void the_folder_keeps_only_the_familys_guard() => FilesInTheFamilysFolder().Must().SequenceEqual(["family.guard"]);
         }

         public class and_the_lock_is_taken_and_released_again : and_the_reader_closes_the_file
         {
            public and_the_lock_is_taken_and_released_again() => Family.LockNamed(LockName).Take(Purpose, WaitTimeout.Zero).Dispose();

            [XF(Skip = OnlyWindowsLetsAReaderOpenAHeldLocksFile, SkipType = typeof(When_a_plain_Windows_reader_has_the_file_of_a_held_lock_of_the_family_open), SkipUnless = nameof(OnWindows))]
            public void the_folder_keeps_only_the_familys_guard() => FilesInTheFamilysFolder().Must().SequenceEqual(["family.guard"]);
         }
      }
   }
}
