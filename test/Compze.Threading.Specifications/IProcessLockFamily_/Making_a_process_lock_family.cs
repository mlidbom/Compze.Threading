using Compze.Must;
using Compze.Threading.Interprocess;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.IProcessLockFamily_;

public class Making_a_process_lock_family : ProcessLockFamilySpecification
{
   [XF] public void over_a_folder_that_does_not_exist_throws_an_ArgumentException() =>
      Invoking(() => IProcessLockFamily.New(new DirectoryInfo(Path.Combine(FamilyFolder.FullName, Guid.NewGuid().ToString())))).Must().Throw<ArgumentException>();

   [XF] public void CreateLock_with_an_empty_lock_name_throws_an_ArgumentException() =>
      Invoking(() => Family.CreateLock("")).Must().Throw<ArgumentException>();

   [XF] public void CreateLock_with_a_lock_name_of_only_whitespace_throws_an_ArgumentException() =>
      Invoking(() => Family.CreateLock(" \t")).Must().Throw<ArgumentException>();

   [XF] public void creates_no_file_in_the_folder() => FilesInTheFamilysFolder().Must().BeEmpty();
}
