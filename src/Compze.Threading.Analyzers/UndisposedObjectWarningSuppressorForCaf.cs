using System.Collections.Immutable;
using Compze.Threading.Analyzers._private;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Compze.Threading.Analyzers;

/// <summary>
/// Suppresses CA2000, the .NET SDK's warning that an object isn't disposed before all references to it are out of scope, where the<br/>
/// object goes through Compze.Threading's <c>caf()</c>, which CA2000 doesn't follow as it follows the BCL's <c>ConfigureAwait(false)</c>:<br/>
/// - an object that the next statement disposes by <c>await using</c> through <c>caf()</c>: <c>await using var _ = it.caf();</c>;<br/>
/// - an object awaited through <c>caf()</c> that its method returns, which hands it to the caller;<br/>
/// - an object awaited through <c>caf()</c> that its method stores in a field or property, which keeps it beyond the method;<br/>
/// - an object awaited through <c>caf()</c> that a <c>using</c> disposes: <c>using var it = await OpenedAsync().caf();</c>.<br/>
/// Every other CA2000 warning stands.
/// </summary>
/// <remarks>
/// Code that awaits through <c>caf()</c> where other code writes <c>ConfigureAwait(false)</c> has the warning about an await without<br/>
/// <c>ConfigureAwait</c>, CA2007, turn <c>await using var it = new X();</c> into <c>var it = new X();</c> followed by<br/>
/// <c>await using var _ = it.caf();</c>. CA2000 knows that an object passes through the BCL's <c>ConfigureAwait</c>, and not that it<br/>
/// passes through <c>caf()</c>: without this suppressor, each such object would need a <c>#pragma</c> of its own.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UndisposedObjectWarningSuppressorForCaf : DiagnosticSuppressor
{
   const string UndisposedObjectWarning = "CA2000";

   //review-naming: CompzeThreading1001 to CompzeThreading1004, the ids of the suppressions, which a consumer sees beside each warning
   //   they suppress, in the build's log and in the IDE. Chosen without asking.
   static readonly SuppressionDescriptor DisposedThroughCafByTheNextStatement = new(
      "CompzeThreading1001",
      UndisposedObjectWarning,
      "The next statement disposes the object by await using, through Compze.Threading's caf(), which CA2000 doesn't follow.");

   static readonly SuppressionDescriptor ReturnedFromAnAwaitThroughCaf = new(
      "CompzeThreading1002",
      UndisposedObjectWarning,
      "The method returns the object, which it awaited through Compze.Threading's caf(), to its caller: CA2000 doesn't follow an object through caf().");

   static readonly SuppressionDescriptor StoredInAFieldOrPropertyFromAnAwaitThroughCaf = new(
      "CompzeThreading1003",
      UndisposedObjectWarning,
      "The method stores the object, which it awaited through Compze.Threading's caf(), in a field or property: CA2000 doesn't follow an object through caf().");

   static readonly SuppressionDescriptor DisposedByAUsingFromAnAwaitThroughCaf = new(
      "CompzeThreading1004",
      UndisposedObjectWarning,
      "A using disposes the object, which the method awaited through Compze.Threading's caf(): CA2000 doesn't follow an object through caf().");

   /// <inheritdoc/>
   public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions { get; } =
      [DisposedThroughCafByTheNextStatement, ReturnedFromAnAwaitThroughCaf, StoredInAFieldOrPropertyFromAnAwaitThroughCaf, DisposedByAUsingFromAnAwaitThroughCaf];

   /// <inheritdoc/>
   public override void ReportSuppressions(SuppressionAnalysisContext context)
   {
      foreach(var warning in context.ReportedDiagnostics)
      {
         var undisposed = UndisposedObject.TheWarningIsAbout(warning, context);
         if(undisposed.IsDisposedThroughCafByTheNextStatement) context.ReportSuppression(Suppression.Create(DisposedThroughCafByTheNextStatement, warning));
         else if(undisposed.IsReturnedFromAnAwaitThroughCaf) context.ReportSuppression(Suppression.Create(ReturnedFromAnAwaitThroughCaf, warning));
         else if(undisposed.IsStoredInAFieldOrPropertyFromAnAwaitThroughCaf) context.ReportSuppression(Suppression.Create(StoredInAFieldOrPropertyFromAnAwaitThroughCaf, warning));
         else if(undisposed.IsDisposedByAUsingFromAnAwaitThroughCaf) context.ReportSuppression(Suppression.Create(DisposedByAUsingFromAnAwaitThroughCaf, warning));
      }
   }
}
