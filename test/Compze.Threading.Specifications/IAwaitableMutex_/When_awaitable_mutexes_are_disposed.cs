using Compze.Must;
using Compze.Threading.Interprocess;
using Compze.Threading.Specifications.TestInfrastructure;
using Compze.Utilities.Tests.Infrastructure;
using Compze.Utilities.Tests.Infrastructure.Diagnostics;
using Compze.Utilities.Tests.Infrastructure.FileSystem;
using Compze.xUnitBDD;
using Xunit;

namespace Compze.Threading.Specifications.IAwaitableMutex_;

///<summary>Disposing an <see cref="IAwaitableMutex"/> releases everything it holds itself, leaving nothing of its own to .NET's finalizers.</summary>
[Collection(nameof(NonParallelCollection))]
public class When_awaitable_mutexes_are_disposed : UniversalTestBase
{
   const long Mutexes = 100;
   readonly TemporaryDirectory _directory = new();
   readonly long _objectsLeftToTheFinalizers;

   public When_awaitable_mutexes_are_disposed() =>
      _objectsLeftToTheFinalizers = Finalization.ObjectsLeftToTheFinalizersBy(() =>
      {
         for(var mutex = 0L; mutex < Mutexes; mutex++)
         {
            using var awaitableMutex = IAwaitableMutex.Global(new FileInfo(Path.Combine(_directory.Directory.FullName, $"mutex-{mutex}")));
            awaitableMutex.TakeUpdateLock().Dispose();
         }
      });

   ///<summary>A mutex that left even one object of its own to the finalizers would have them count at least <see cref="Mutexes"/>.<br/>
   /// They count a few others, about five, however many mutexes are made, and as many for code that leaves nothing, such as making and<br/>
   /// disposing a <see cref="ThreadLocal{T}"/>: what other threads in the test process drop meanwhile.</summary>
   [XF] public void they_leave_nothing_of_their_own_to_the_finalizers() => _objectsLeftToTheFinalizers.Must().BeLessThan(Mutexes);

   protected override void DisposeInternal() => _directory.Dispose();
}
