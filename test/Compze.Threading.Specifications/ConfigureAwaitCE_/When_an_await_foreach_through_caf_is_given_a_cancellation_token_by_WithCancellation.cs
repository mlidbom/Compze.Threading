using System.Runtime.CompilerServices;
using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.ConfigureAwaitCE_;

///<summary>An <c>await foreach</c> through <see cref="ConfigureAwaitCE"/>'s caf, of <c>source.WithCancellation(token).caf()</c>: the<br/>
/// source enumerates with the token, as without caf.</summary>
public class When_an_await_foreach_through_caf_is_given_a_cancellation_token_by_WithCancellation
{
   [XF] public async Task canceling_the_token_during_the_loop_cancels_the_loop() =>
      await InvokingAsync(async () =>
      {
         using var cancellation = new CancellationTokenSource();
         await foreach(var _ in TwoItemsUnlessCanceledBetweenThemAsync().WithCancellation(cancellation.Token).caf()) await cancellation.CancelAsync();
      }).Must().ThrowAsync<OperationCanceledException>();

   ///<summary>Gives a second item only if its cancellation token wasn't canceled after the first: so that if the token doesn't reach<br/>
   /// it, the loop ends without an exception, and the specification fails at once instead of waiting.</summary>
   static async IAsyncEnumerable<int> TwoItemsUnlessCanceledBetweenThemAsync([EnumeratorCancellation] CancellationToken cancellation = default)
   {
      yield return 1;
      await Task.Yield();
      cancellation.ThrowIfCancellationRequested();
      yield return 2;
   }
}
