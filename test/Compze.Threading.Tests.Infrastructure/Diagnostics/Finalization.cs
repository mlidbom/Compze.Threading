namespace Compze.Threading.Tests.Infrastructure.Diagnostics;

///<summary>Counts the objects code drops without disposing them, leaving them to .NET's finalizers: such as to specify that disposing an object<br/>
/// releases everything it holds.</summary>
///<remarks>An object with a finalizer that is dropped undisposed lives on until the finalizer thread has run its finalizer, at least one more<br/>
/// garbage collection, and the finalizer thread does work that its owner's disposal would have done.</remarks>
public static class Finalization
{
   ///<summary>How many objects with a finalizer <paramref name="action"/> dropped undisposed, as the garbage collector counts them.</summary>
   ///<remarks>It measures the second call, so that what only the first call drops, such as what is dropped as static fields are initialized on<br/>
   /// first use, doesn't count. Before it, it collects what was dropped before, and runs its finalizers, so that only what <paramref name="action"/><br/>
   /// drops is counted. What other threads drop meanwhile counts too, so a specification that uses it runs alone, in a collection that disables<br/>
   /// parallelization, and even so counts a few objects that the test process's other threads drop.</remarks>
   public static long ObjectsLeftToTheFinalizersBy(Action action)
   {
      action();

      GC.Collect();
      GC.WaitForPendingFinalizers();
      GC.Collect();

      action();

      GC.Collect();
      return GC.GetGCMemoryInfo(GCKind.FullBlocking).FinalizationPendingCount;
   }
}
