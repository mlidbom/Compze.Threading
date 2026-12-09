using Compze.Must;
using Compze.Threading.Interprocess.ResourceAccess;
using Compze.Threading.Specifications.IInterprocessObject_.TestInfrastructure;
using Compze.Utilities.Tests.Infrastructure;
using Compze.Utilities.Tests.Infrastructure.FileSystem;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.IInterprocessObject_;

///<summary>A file of a few bytes, as an earlier version of Compze.Threading.Interprocess writes for a short value: a creator writes its whole header<br/>
/// at once, so this is no file of a creation cut short, and it is unreadable, not missing.</summary>
public class When_an_objects_file_is_shorter_than_a_header_but_not_empty : UniversalTestBase
{
   static readonly byte[] ContentOfTheShortFile = [2, 0, 0, 0, (byte)'{', (byte)'}'];
   readonly TemporaryDirectory _directory = new();
   readonly IInterprocessObject<SharedObject> _instance;

   public When_an_objects_file_is_shorter_than_a_header_but_not_empty()
   {
      File.WriteAllBytes(TheFile.FullName, ContentOfTheShortFile);
      _instance = InterprocessObjectIn.Open("shared", new SharedObjectSerializer(), () => new SharedObject(), 4096, _directory.Directory);
   }

   FileInfo TheFile => _directory.File("shared.mmf");

   protected override void DisposeInternal()
   {
      _instance.Dispose();
      _directory.Dispose();
   }

   [XF] public void a_read_throws_an_InterprocessObjectDeserializationException() =>
      Invoking(() => _instance.Read(it => it.Name)).Must().Throw<InterprocessObjectDeserializationException>();

   [XF] public void a_new_instance_leaves_the_file_as_it_was() => File.ReadAllBytes(TheFile.FullName).Must().SequenceEqual(ContentOfTheShortFile);
}
