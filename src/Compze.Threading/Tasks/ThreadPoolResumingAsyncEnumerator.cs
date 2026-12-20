using System.Runtime.CompilerServices;
using JetBrains.Annotations;

namespace Compze.Threading.Tasks;

///<summary>The enumerator of an <c>await foreach</c> through <c>caf()</c>, which <see cref="ThreadPoolResumingAsyncEnumerable{T}"/><br/>
/// gives: the loop awaits <see cref="MoveNextAsync"/> before each step, and <see cref="DisposeAsync"/> at the end, each resuming on the<br/>
/// thread pool. The code the compiler generates for <c>await foreach</c> calls its members, and no other code needs to.</summary>
#pragma warning disable CA1815 // Used only by the code the compiler generates for await foreach, it is never compared: the BCL's enumerator of a ConfiguredCancelableAsyncEnumerable has no equality either.
public readonly struct ThreadPoolResumingAsyncEnumerator<T>
#pragma warning restore CA1815
{
   readonly ConfiguredCancelableAsyncEnumerable<T>.Enumerator _enumerator;

   ///<summary>Takes over <paramref name="enumerator"/>, which its <see cref="DisposeAsync"/> disposes.</summary>
   [MustDisposeResource]
   internal ThreadPoolResumingAsyncEnumerator([HandlesResourceDisposal] ConfiguredCancelableAsyncEnumerable<T>.Enumerator enumerator) => _enumerator = enumerator;

   ///<summary>The item of the current step.</summary>
   public T Current => _enumerator.Current;

   ///<summary>Advances to the next item, awaited before each step: resumes on the thread pool, and gives false when there is none.</summary>
   public ThreadPoolResumingValueTaskAwaitable<bool> MoveNextAsync() => new(_enumerator.MoveNextAsync());

   ///<summary>Disposes the source's enumerator, awaited when the loop ends: resumes on the thread pool.</summary>
   public ThreadPoolResumingValueTaskAwaitable DisposeAsync() => new(_enumerator.DisposeAsync());
}
