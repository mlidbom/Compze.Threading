using Compze.Must;
using Compze.xUnitBDD;

using static Compze.Threading.Specifications.TestInfrastructure.ConsumerBuild;

namespace Compze.Threading.Specifications.ConfigureAwaitCE_.In_a_consumers_build;

///<summary>The suppressor that Compze.Threading's package gives its consumers' compilers takes back only the CA2000 warnings that caf<br/>
/// alone causes: a warning of an object that may really be left undisposed stands.</summary>
public class The_undisposed_object_warning_CA2000_still_warns_of
{
   [XF] public async Task an_object_never_disposed() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task UseAsync()
                                               {
                                                  var it = new Owned("it");
                                                  await Task.Yield();
                                               }
                                               """)).Must().SequenceEqual(["""new Owned("it") warns"""]);

   [XF] public async Task an_object_awaited_through_caf_and_never_disposed() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task UseAsync()
                                               {
                                                  var it = await CreatedAsync("it").caf();
                                                  await Task.Yield();
                                               }
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") warns"""]);

   [XF] public async Task an_object_with_a_statement_between_it_and_the_await_using_that_disposes_it_through_caf() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task UseAsync(bool leaving)
                                               {
                                                  var it = new Owned("it");
                                                  if(leaving) return;
                                                  await using var _ = it.caf();
                                               }
                                               """)).Must().SequenceEqual(["""new Owned("it") warns"""]);

   [XF] public async Task an_object_beside_another_that_the_next_statement_disposes_through_caf() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task UseAsync()
                                               {
                                                  var it = new Owned("it");
                                                  var other = new Owned("other");
                                                  await using var _ = other.caf();
                                               }
                                               """)).Must().SequenceEqual(["""new Owned("it") warns""", """new Owned("other") is suppressed"""]);

   [XF] public async Task an_object_awaited_through_caf_in_a_method_that_returns_no_value() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task DiscardingItAsync() => await CreatedAsync("it").caf();
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") warns"""]);

   [XF] public async Task an_object_whose_next_statement_disposes_what_a_caf_of_its_own_returns() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task UseAsync()
                                               {
                                                  var it = new OwnedWithACafOfItsOwn();
                                                  await using var _ = it.caf();
                                               }
                                               """)).Must().SequenceEqual(["new OwnedWithACafOfItsOwn() warns"]);
}
