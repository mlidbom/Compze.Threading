using BenchmarkDotNet.Attributes;
using Compze.Threading.Interprocess.ResourceAccess;

namespace Compze.Threading.Benchmarks;

///<summary>What creating an <see cref="IInterprocessObject{T}"/> costs when its file doesn't exist yet: the first instance of each object, which<br/>
/// writes its file. Code that makes an object per run, as specifications making a new registry each do, pays it every time.</summary>
///<remarks>The files are made in <c>%LOCALAPPDATA%\Compze\Benchmarks\InterprocessObjectCreation</c>, which Windows Defender scans as it scans<br/>
/// most folders an application keeps its files in, unlike a folder excluded from scanning: what each file written costs there is the cost to<br/>
/// measure. Each iteration makes its objects in a folder of its own, and deletes it after.</remarks>
[MemoryDiagnoser]
[InvocationCount(200)]
public class InterprocessObjectCreationBenchmarks
{
   static readonly DirectoryInfo Root = new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Compze", "Benchmarks", "InterprocessObjectCreation"));
   static readonly IInterprocessObjectSerializer<Value> Serializer = IInterprocessObjectSerializer.Json<Value>();

   DirectoryInfo _folder = null!;
   int _objectsCreated;

   [IterationSetup] public void MakeAFolderForTheIteration()
   {
      _folder = Root.CreateSubdirectory(Guid.NewGuid().ToString("N"));
      _objectsCreated = 0;
   }

   [IterationCleanup] public void DeleteTheIterationsFolder() => _folder.Delete(recursive: true);

   [Benchmark] public void Creating_an_object_whose_file_does_not_exist()
   {
      using var created = IInterprocessObject.NewGlobal(new FileInfo(Path.Combine(_folder.FullName, $"{_objectsCreated++}.mmf")), Serializer, () => new Value(), maxBytes: 64 * 1024);
   }

   public sealed class Value
   {
      public string Name { get; set; } = "Default";
   }
}
