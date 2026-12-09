using Compze.Threading.Interprocess;
using Compze.Utilities.Tests.Infrastructure;
using Compze.Utilities.Tests.Infrastructure.FileSystem;

namespace Compze.Threading.Specifications.IProcessLockFamily_;

///<summary>What the specifications of <see cref="IProcessLockFamily"/> start from: a family over a folder of its own, which no other specification,<br/>
/// nor another run of this one, uses. Teardown releases the holds taken through <see cref="Holding"/> and deletes the folder.</summary>
public abstract class ProcessLockFamilySpecification : UniversalTestBase
{
   ///<summary>How long a specification waits for something that should happen: only a broken implementation takes this long.</summary>
   protected static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

   ///<summary>What the specifications take a lock for, which those who wait for it are told.</summary>
   protected const string Purpose = "specifying IProcessLockFamily";

   ///<summary>The lock name the specifications take, unless they say otherwise.</summary>
   protected const string LockName = "endpoint 1 against store 7";

   readonly TemporaryDirectory _familyFolder = new();
   readonly List<IProcessLockHold> _holds = [];

   protected ProcessLockFamilySpecification() => Family = AnotherInstanceOfTheFamily();

   protected DirectoryInfo FamilyFolder => _familyFolder.Directory;

   protected IProcessLockFamily Family { get; }

   ///<summary>Another <see cref="IProcessLockFamily"/> over the folder of <see cref="Family"/>, made as another process would make it.</summary>
   protected IProcessLockFamily AnotherInstanceOfTheFamily() => IProcessLockFamily.New(FamilyFolder);

   ///<summary>The names of the files in the family's folder.</summary>
   protected IReadOnlyList<string> FilesInTheFamilysFolder() => FamilyFolder.GetFiles().Select(it => it.Name).ToList();

   ///<summary>Returns <paramref name="hold"/>, to be released as the specification ends, if it isn't null.</summary>
   protected IProcessLockHold? Holding(IProcessLockHold? hold)
   {
      if(hold != null) _holds.Add(hold);
      return hold;
   }

   protected override async Task DisposeAsyncInternal()
   {
      _holds.ForEach(it => it.Dispose());
      _familyFolder.Dispose();
      await base.DisposeAsyncInternal();
   }
}
