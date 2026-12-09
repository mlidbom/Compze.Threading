using Compze.Must;
using Compze.Threading.Specifications.IProcessLockFamily_.Infrastructure;
using Compze.Utilities.Tests.Infrastructure.XUnit;
using Compze.xUnitBDD;

namespace Compze.Threading.Specifications.IProcessLockFamily_;

///<summary>On Unix .NET locks files with <c>flock</c>, unless its file locking is turned off: then neither a lock's file nor the family's guard keeps<br/>
/// anyone out, and taking a lock of the family must fail rather than let a second holder in, or delete a file another holds.</summary>
public class When_dotnets_file_locking_is_turned_off : ProcessLockFamilySpecification
{
   public static bool OnWindows => OperatingSystem.IsWindows();

   const string OnlyUnixLocksFilesWithFlock = "Only on Unix does .NET lock files with flock, which can be turned off.";

   [XF(Skip = OnlyUnixLocksFilesWithFlock, SkipType = typeof(When_dotnets_file_locking_is_turned_off), SkipWhen = nameof(OnWindows))]
   public async Task taking_a_lock_of_the_family_throws_a_StateAssertionFailedException() =>
      (await ExplicitTestInAChildProcess.RunAsync(typeof(ProcessLockFamilyScenariosForAChildProcess),
                                                  nameof(ProcessLockFamilyScenariosForAChildProcess.taking_the_lock_throws_a_StateAssertionFailedException),
                                                  Patience,
                                                  new Dictionary<string, string>
                                                  {
                                                     ["DOTNET_SYSTEM_IO_DISABLEFILELOCKING"] = "true",
                                                     [ProcessLockFamilyScenariosForAChildProcess.FolderVariable] = FamilyFolder.FullName,
                                                     [ProcessLockFamilyScenariosForAChildProcess.LockNameVariable] = LockName
                                                  }))
     .Must().Contain(ExplicitTestInAChildProcess.SummaryOfOnePassingTest);
}
