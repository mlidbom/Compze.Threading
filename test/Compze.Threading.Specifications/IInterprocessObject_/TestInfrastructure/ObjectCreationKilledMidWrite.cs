using System.Diagnostics;
using Compze.Threading.Interprocess.ResourceAccess;
using Compze.xUnitBDD;

namespace Compze.Threading.Specifications.IInterprocessObject_.TestInfrastructure;

///<summary>An object whose default can be 64 MB, and the explicit scenario that creates it in a process of its own, which is killed while it writes<br/>
/// the object's file: run by <see cref="When_a_process_is_killed_while_creating_an_objects_file"/>.</summary>
public class ObjectCreationKilledMidWrite
{
   internal const string DirectoryVariable = "COMPZE_INTERRUPTED_CREATION_DIRECTORY";

   ///<summary>The size of a default of a generation other than 0, which it fills with its generation. A copy this large doesn't write its first<br/>
   /// bytes first, and takes 3 ms or more, while a kill from a thread of the process lands about 1.6 ms after it begins.</summary>
   const int PayloadSize = 64 * 1024 * 1024;

   ///<summary>Creates the object with a default of generation 2, and is killed while it writes it: then sleeps, so it never passes.</summary>
   [XF(Explicit = true)] public void create_the_object_and_be_killed_while_its_file_is_written()
   {
      Open(new DirectoryInfo(Environment.GetEnvironmentVariable(DirectoryVariable)!), defaultGeneration: 2, killsThisProcessWhileItsDefaultIsWritten: true).Dispose();
      Thread.Sleep(TimeSpan.FromMinutes(1));
   }

   internal static IInterprocessObject<Value> Open(DirectoryInfo directory, byte defaultGeneration = 0, bool killsThisProcessWhileItsDefaultIsWritten = false) =>
      IInterprocessObject.NewGlobal(new FileInfo(Path.Combine(directory.FullName, "shared.mmf")),
                                    new Serializer(killsThisProcessWhileItsDefaultIsWritten),
                                    () => new Value { Generation = defaultGeneration },
                                    PayloadSize);

   internal sealed class Value
   {
      internal byte Generation { get; init; }
   }

   sealed class Serializer : IInterprocessObjectSerializer<Value>
   {
      readonly bool _killsThisProcessWhileItsDefaultIsWritten;

      internal Serializer(bool killsThisProcessWhileItsDefaultIsWritten) => _killsThisProcessWhileItsDefaultIsWritten = killsThisProcessWhileItsDefaultIsWritten;

      public byte[] Serialize(Value instance)
      {
         if(instance.Generation == 0) return [0];
         var generation = new byte[PayloadSize];
         Array.Fill(generation, instance.Generation);
         if(_killsThisProcessWhileItsDefaultIsWritten) KillThisProcessWhileItWrites();
         return generation;
      }

      public Value Deserialize(byte[] data) => data switch
      {
         [0] => new Value(),
         _ when data.Length == PayloadSize && !data.AsSpan().ContainsAnyExcept(data[0]) => new Value { Generation = data[0] },
         _ => throw new InvalidDataException("A reader found a partially written default.")
      };

      ///<summary>Kills this process from a thread of its own, as the serializer hands over the default, which the object then writes into its file.</summary>
      static void KillThisProcessWhileItWrites() => new Thread(() => Process.GetCurrentProcess().Kill()) { IsBackground = true }.Start();
   }
}
