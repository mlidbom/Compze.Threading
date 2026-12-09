using Compze.Must;
using Compze.xUnitBDD;

using static Compze.Threading.Specifications.TestInfrastructure.ConsumerBuild;

namespace Compze.Threading.Specifications.ConfigureAwaitCE_.In_a_consumers_build;

///<summary>CA2000 follows an object through the BCL's <c>ConfigureAwait(false)</c>, and not through caf: the suppressor that<br/>
/// Compze.Threading's package gives its consumers' compilers takes back the warnings that caf alone causes.</summary>
public class The_undisposed_object_warning_CA2000_is_suppressed_for
{
   [XF] public async Task an_object_that_the_next_statement_disposes_by_an_await_using_declaration_through_caf() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task UseAsync()
                                               {
                                                  var it = new Owned("it");
                                                  await using var _ = it.caf();
                                                  await Task.Yield();
                                               }
                                               """)).Must().SequenceEqual(["""new Owned("it") is suppressed"""]);

   [XF] public async Task an_object_that_the_next_statement_disposes_by_an_await_using_statement_through_caf() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task UseAsync()
                                               {
                                                  var it = new Owned("it");
                                                  await using(it.caf())
                                                  {
                                                     await Task.Yield();
                                                  }
                                               }
                                               """)).Must().SequenceEqual(["""new Owned("it") is suppressed"""]);

   [XF] public async Task an_object_awaited_through_caf_that_the_next_statement_disposes_through_caf() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task UseAsync()
                                               {
                                                  var it = await CreatedAsync("it").caf();
                                                  await using var _ = it.caf();
                                                  await Task.Yield();
                                               }
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") is suppressed"""]);

   [XF] public async Task an_object_awaited_through_caf_that_a_using_declaration_disposes() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task UseAsync()
                                               {
                                                  using var it = await CreatedAsync("it").caf();
                                                  await Task.Yield();
                                               }
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") is suppressed"""]);

   [XF] public async Task an_object_awaited_through_caf_that_an_await_using_declaration_disposes() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task UseAsync()
                                               {
                                                  await using var it = await CreatedAsync("it").caf();
                                                  await Task.Yield();
                                               }
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") is suppressed"""]);

   [XF] public async Task an_object_awaited_through_caf_that_a_using_statement_declares_and_disposes() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task UseAsync()
                                               {
                                                  using(var it = await CreatedAsync("it").caf())
                                                  {
                                                     await Task.Yield();
                                                  }
                                               }
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") is suppressed"""]);

   [XF] public async Task an_object_awaited_through_caf_that_a_using_statement_disposes() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task UseAsync()
                                               {
                                                  using(await CreatedAsync("it").caf())
                                                  {
                                                     await Task.Yield();
                                                  }
                                               }
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") is suppressed"""]);

   [XF] public async Task an_object_awaited_through_caf_that_a_return_statement_returns() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task<Owned> HandedToTheCallerAsync()
                                               {
                                                  await Task.Yield();
                                                  return await CreatedAsync("it").caf();
                                               }
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") is suppressed"""]);

   [XF] public async Task an_object_awaited_through_caf_that_an_expression_bodied_method_returns() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task<IDisposable> HandedToTheCallerAsync() => await CreatedAsync("it").caf();
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") is suppressed"""]);

   [XF] public async Task an_object_awaited_through_caf_in_a_branch_of_a_returned_conditional() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task<Owned?> HandedToTheCallerAsync(bool wanted) => wanted ? await CreatedAsync("it").caf() : null;
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") is suppressed"""]);

   [XF] public async Task an_object_awaited_through_caf_that_its_method_stores_in_a_field() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static Owned? _current;

                                               static async Task KeepAsync() => _current = await CreatedAsync("it").caf();
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") is suppressed"""]);

   [XF] public async Task an_object_awaited_through_caf_that_its_method_stores_in_a_property() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static Owned? Current { get; set; }

                                               static async Task KeepAsync()
                                               {
                                                  Current = await CreatedAsync("it").caf();
                                               }
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") is suppressed"""]);

   [XF] public async Task an_object_awaited_through_caf_in_an_arm_of_a_returned_switch_expression() =>
      (await UndisposedObjectWarningsCompiling("""
                                               static async Task<Owned?> HandedToTheCallerAsync(int which) => which switch
                                               {
                                                  1 => await CreatedAsync("it").caf(),
                                                  _ => null
                                               };
                                               """)).Must().SequenceEqual(["""CreatedAsync("it") is suppressed"""]);
}
