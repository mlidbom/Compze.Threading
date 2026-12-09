using Compze.Must;
using Compze.Threading.Interprocess.ResourceAccess;
using Compze.Threading.Specifications.IInterprocessObject_.TestInfrastructure;
using Compze.Utilities.Tests.Infrastructure;
using Compze.Utilities.Tests.Infrastructure.FileSystem;
using Compze.Utilities.Tests.Infrastructure.XUnit;
using Compze.xUnitBDD;

namespace Compze.Threading.Specifications.IInterprocessObject_;

///<summary>An instance is open over an object whose file was deleted, when another process creates the file anew, with a default of 64 MB, and is<br/>
/// killed while it writes it. The kill lands while the default is written, as a rule, or else just after: whichever it is, no instance may find<br/>
/// the file partly written.</summary>
public class When_a_process_is_killed_while_creating_an_objects_file : UniversalTestBase
{
   static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

   readonly TemporaryDirectory _directory = new();
   readonly IInterprocessObject<ObjectCreationKilledMidWrite.Value> _instanceOpenedBefore;

   public When_a_process_is_killed_while_creating_an_objects_file()
   {
      _instanceOpenedBefore = ObjectCreationKilledMidWrite.Open(_directory.Directory);
      _instanceOpenedBefore.Delete();
   }

   protected override async Task InitializeAsyncInternal()
   {
      await base.InitializeAsyncInternal();
      await using var creator = ExplicitTestInAChildProcess.Start(typeof(ObjectCreationKilledMidWrite),
                                                                  nameof(ObjectCreationKilledMidWrite.create_the_object_and_be_killed_while_its_file_is_written),
                                                                  new Dictionary<string, string> { [ObjectCreationKilledMidWrite.DirectoryVariable] = _directory.Directory.FullName });
      (await creator.OutputOnceItExitsAsync(Patience)).Must().Satisfy(it => !it.Contains(ExplicitTestInAChildProcess.SummaryOfOnePassingTest, StringComparison.Ordinal));
   }

   protected override void DisposeInternal()
   {
      _instanceOpenedBefore.Dispose();
      _directory.Dispose();
   }

   [XF] public void a_new_instance_reads_its_own_default_or_the_killed_creators_whole() =>
      ANewInstanceReadsTheGeneration().Must().Satisfy(it => it is 0 or 2);

   [XF] public void once_a_new_instance_is_created_the_instance_opened_before_reads_what_it_reads() =>
      new { ANewInstanceReads = ANewInstanceReadsTheGeneration(), TheInstanceOpenedBeforeReads = _instanceOpenedBefore.Read(it => it.Generation) }
        .Must().Satisfy(it => it.ANewInstanceReads == it.TheInstanceOpenedBeforeReads);

   byte ANewInstanceReadsTheGeneration()
   {
      using var newInstance = ObjectCreationKilledMidWrite.Open(_directory.Directory);
      return newInstance.Read(it => it.Generation);
   }
}
