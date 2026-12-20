using Compze.Must;
using Compze.Threading.Interprocess;
using Compze.Threading.Specifications.TestInfrastructure;
using Compze.Threading.Tests.Infrastructure;
using Compze.Threading.Tests.Infrastructure.Diagnostics;
using Compze.Threading.Tests.Infrastructure.FileSystem;
using Compze.xUnitBDD;
using Xunit;

namespace Compze.Threading.Specifications.IAwaitableMutex_;

///<summary>Disposing an <see cref="IAwaitableMutex"/> releases everything it holds itself, leaving .NET's finalizers nothing of its own.</summary>
///<remarks>What the system <see cref="Mutex"/> it locks with leaves is .NET's: on Linux, a disposed named <see cref="Mutex"/> leaves two objects to<br/>
/// the finalizers, on Windows none.</remarks>
[Collection(nameof(NonParallelCollection))]
public class When_awaitable_mutexes_are_disposed : UniversalTestBase
{
   const long Mutexes = 100;
   static readonly NamedWaitHandleOptions EveryUserAndSession = new() { CurrentUserOnly = false, CurrentSessionOnly = false };
   readonly TemporaryDirectory _directory = new();
   readonly long _objectsTheyLeaveToTheFinalizers;
   readonly long _objectsAsManyDisposedSystemMutexesLeaveToTheFinalizers;

   public When_awaitable_mutexes_are_disposed()
   {
      _objectsTheyLeaveToTheFinalizers = Finalization.ObjectsLeftToTheFinalizersBy(() =>
      {
         for(var mutex = 0L; mutex < Mutexes; mutex++)
         {
            using var awaitableMutex = IAwaitableMutex.NewGlobal(new FileInfo(Path.Combine(_directory.Directory.FullName, $"mutex-{mutex}")));
            awaitableMutex.TakeUpdateLock().Dispose();
         }
      });

      _objectsAsManyDisposedSystemMutexesLeaveToTheFinalizers = Finalization.ObjectsLeftToTheFinalizersBy(() =>
      {
         for(var mutex = 0L; mutex < Mutexes; mutex++)
            new Mutex(initiallyOwned: false, $@"Global\{nameof(When_awaitable_mutexes_are_disposed)}-{mutex}", EveryUserAndSession).Dispose();
      });
   }

   ///<summary>Had each left even one object of its own to the finalizers, they would leave at least <see cref="Mutexes"/> more than as many<br/>
   /// disposed system mutexes do. The finalizers count a few others in each measurement, about five to ten, however many mutexes are made, and as<br/>
   /// many for code that leaves nothing: what other threads in the test process drop meanwhile. So fewer than half that many more is none.</summary>
   [XF] public void none_leaves_an_object_of_its_own_to_the_finalizers() =>
      _objectsTheyLeaveToTheFinalizers.Must().BeLessThan(_objectsAsManyDisposedSystemMutexesLeaveToTheFinalizers + Mutexes / 2);

   protected override void DisposeInternal() => _directory.Dispose();
}
