using System.Buffers.Binary;
using Compze.Must;
using Compze.Threading.Interprocess.ResourceAccess;
using Compze.Threading.Specifications.IInterprocessObject_.TestInfrastructure;
using Compze.Utilities.Tests.Infrastructure;
using Compze.Utilities.Tests.Infrastructure.FileSystem;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.IInterprocessObject_;

///<summary>An object's file as a process killed while creating it leaves it, made by hand: empty, or with a format word of 0, which a creator<br/>
/// writes over last. Such a file reads as missing, as a deleted object's does, until a new instance creates it again.</summary>
public abstract class When_an_objects_file_is_incomplete : UniversalTestBase
{
   const int MaxBytes = 4096;
   readonly TemporaryDirectory _directory = new();
   readonly IInterprocessObject<SharedObject> _instanceOpenedBefore;

   protected When_an_objects_file_is_incomplete(byte[] contentOfTheIncompleteFile)
   {
      _instanceOpenedBefore = AnInstance();
      _instanceOpenedBefore.Update(it => it.Name = "Before the file became incomplete");
      _instanceOpenedBefore.Delete();
      File.WriteAllBytes(_directory.File("shared.mmf").FullName, contentOfTheIncompleteFile);
   }

   IInterprocessObject<SharedObject> AnInstance() => InterprocessObjectIn.Open("shared", new SharedObjectSerializer(), () => new SharedObject(), MaxBytes, _directory.Directory);

   protected override void DisposeInternal()
   {
      _instanceOpenedBefore.Dispose();
      _directory.Dispose();
   }

   [Fact] public void a_read_of_an_instance_opened_before_throws_a_FileNotFoundException() =>
      Invoking(() => _instanceOpenedBefore.Read(it => it.Name, TestContext.Current.CancellationToken)).Must().Throw<FileNotFoundException>();

   [Fact] public void ReplaceIfUnreadable_of_an_instance_opened_before_returns_null_as_it_writes_nothing() =>
      _instanceOpenedBefore.ReplaceIfUnreadable(new SharedObject { Name = "Replacement" }, TestContext.Current.CancellationToken).Must().BeNull();

   [Fact] public void a_new_instance_reads_the_default()
   {
      using var newInstance = AnInstance();
      newInstance.Read(it => it.Name, TestContext.Current.CancellationToken).Must().Be(new SharedObject().Name);
   }

   [Fact] public void once_a_new_instance_is_created_the_instance_opened_before_reads_the_default()
   {
      using var newInstance = AnInstance();
      _instanceOpenedBefore.Read(it => it.Name, TestContext.Current.CancellationToken).Must().Be(new SharedObject().Name);
   }

   public class that_is_empty : When_an_objects_file_is_incomplete
   {
      public that_is_empty() : base([]) {}
   }

   public class that_is_full_length_with_a_format_word_of_zero : When_an_objects_file_is_incomplete
   {
      public that_is_full_length_with_a_format_word_of_zero() : base(AFullLengthFileWithAFormatWordOfZero()) {}

      ///<summary>A file as a creator killed just before writing its format word leaves it: a header whose format word is 0, with the slots'<br/>
      /// capacity and a commit of an empty value, and slots of <see cref="MaxBytes"/> each.</summary>
      static byte[] AFullLengthFileWithAFormatWordOfZero()
      {
         var file = new byte[16 + 2 * MaxBytes];
         BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(sizeof(int)), MaxBytes);
         return file;
      }
   }
}
