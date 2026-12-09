using System.Runtime.CompilerServices;

namespace Compze.Threading.Tasks;

///<summary>What <c>await foreach(var item in source.caf())</c> enumerates, in place of the BCL's<br/>
/// <see cref="ConfiguredCancelableAsyncEnumerable{T}"/>: each step of the loop, and the disposal of its enumerator at the end, resumes<br/>
/// on the thread pool, as <see cref="TaskAwaitableResumingOnTheThreadPool"/> describes. The code the compiler generates for<br/>
/// <c>await foreach</c> calls <see cref="GetAsyncEnumerator"/>, and no other code needs to.</summary>
///<remarks>With a cancellation token, <c>source.WithCancellation(token).caf()</c>. Whatever the BCL's <c>ConfigureAwait</c> configured<br/>
/// what <c>caf()</c> is applied to, the loop resumes on the thread pool without capturing the <see cref="SynchronizationContext"/>.<br/>
/// It and its <see cref="AsyncEnumeratorResumingOnTheThreadPool{T}"/> are structs, which the compiler finds by their members, not by<br/>
/// an interface: each step costs what <c>caf()</c> costs an await of a <see cref="ValueTask{TResult}"/>, which<br/>
/// <see cref="ConfigureAwaitCE"/> says, and nothing more.</remarks>
#pragma warning disable CA1815 // Used only by the code the compiler generates for await foreach, it is never compared: the BCL's ConfiguredCancelableAsyncEnumerable has no equality either.
public readonly struct AsyncEnumerableResumingOnTheThreadPool<T>
#pragma warning restore CA1815
{
   //review-naming: AsyncEnumerableResumingOnTheThreadPool, after AsyncDisposableResumingOnTheThreadPool, which caf() returns for an
   //   await using. Chosen without asking.

   readonly ConfiguredCancelableAsyncEnumerable<T> _enumerable;

   internal AsyncEnumerableResumingOnTheThreadPool(IAsyncEnumerable<T> enumerable) => _enumerable = enumerable.ConfigureAwait(continueOnCapturedContext: false);

   internal AsyncEnumerableResumingOnTheThreadPool(ConfiguredCancelableAsyncEnumerable<T> enumerable) => _enumerable = enumerable.ConfigureAwait(continueOnCapturedContext: false);

   ///<summary>Starts the enumeration, with the cancellation token given by <c>WithCancellation</c>, if any, for <c>await foreach</c>.</summary>
   public AsyncEnumeratorResumingOnTheThreadPool<T> GetAsyncEnumerator() => new(_enumerable.GetAsyncEnumerator());
}
