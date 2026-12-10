using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using Compze.Must;
using Compze.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace Compze.Threading.Specifications.TestInfrastructure;

/// <summary>
/// Code a consumer of Compze.Threading writes, compiled as the consumer's build compiles it: with CA2000, the .NET SDK's warning that an<br/>
/// object isn't disposed before all references to it are out of scope, turned on, and with the analyzers Compze.Threading's package<br/>
/// gives its consumers' compilers.
/// </summary>
static class ConsumerBuild
{
   const string UndisposedObjectWarning = "CA2000";

   static readonly Lazy<ImmutableArray<DiagnosticAnalyzer>> Analyzers = new(TheUndisposedObjectWarningAndThePackagesAnalyzers);

   static readonly CSharpCompilation Consumer = CSharpCompilation.Create(
      "Consumer",
      references: new[] { typeof(object).Assembly, Assembly.Load("System.Runtime"), typeof(ConfigureAwaitCE).Assembly }
                 .Select(assembly => MetadataReference.CreateFromFile(assembly.Location)),
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
              .WithSpecificDiagnosticOptions([new KeyValuePair<string, ReportDiagnostic>(UndisposedObjectWarning, ReportDiagnostic.Warn)]));

   /// <summary>
   /// Each CA2000 warning that compiling <paramref name="members"/> gives, in the order of the code: the code that creates the object<br/>
   /// it is about, where CA2000 reports it, followed by <c>warns</c>, or by <c>is suppressed</c> when an analyzer of the package<br/>
   /// suppresses it, so that the consumer's build doesn't show it.
   /// </summary>
   /// <remarks>
   /// <paramref name="members"/> are members of a static class of the consumer's, which may use:<br/>
   /// - <c>Owned</c>, an object to dispose, created as <c>new Owned("a name")</c>;<br/>
   /// - <c>CreatedAsync("a name")</c>, a <c>Task&lt;Owned&gt;</c> that gives an <c>Owned</c> created for the caller to dispose;<br/>
   /// - <c>OwnedWithACafOfItsOwn</c>, an object to dispose that has a method <c>caf()</c> of its own, which isn't Compze.Threading's.
   /// </remarks>
   public static async Task<IReadOnlyList<string>> UndisposedObjectWarningsCompiling(string members)
   {
      var source = ConsumerSource(members);
      var cancellation = TestContext.Current.CancellationToken;
      var compilation = Compiling(source);
      compilation.GetDiagnostics(cancellation).Where(it => it.Severity == DiagnosticSeverity.Error).Select(it => it.ToString()).Must().BeEmpty();

      var checkedByTheAnalyzers = compilation.WithAnalyzers(Analyzers.Value, new CompilationWithAnalyzersOptions(
                                                               new AnalyzerOptions([]),
                                                               onAnalyzerException: null,
                                                               concurrentAnalysis: false,
                                                               logAnalyzerExecutionTime: false,
                                                               reportSuppressedDiagnostics: true));
      var warnings = await checkedByTheAnalyzers.GetAnalyzerDiagnosticsAsync(cancellation);
      return [..warnings.Where(it => it.Id == UndisposedObjectWarning)
                        .OrderBy(it => it.Location.SourceSpan.Start)
                        .Select(it => $"{source.Substring(it.Location.SourceSpan.Start, it.Location.SourceSpan.Length)} {(it.IsSuppressed ? "is suppressed" : "warns")}")];
   }

   /// <summary>
   /// The message of each error that compiling <paramref name="members"/> gives, as the compiler's id and its message, such as<br/>
   /// <c>CS0619: 'TaskRunCE.extension(Task).RunOnDedicatedThreadAsync(Func&lt;Task&gt;)' is obsolete: '…'</c>. <paramref name="members"/> may use what<br/>
   /// <see cref="UndisposedObjectWarningsCompiling"/> says.
   /// </summary>
   public static IReadOnlyList<string> ErrorsCompiling(string members) =>
      [..Compiling(ConsumerSource(members)).GetDiagnostics(TestContext.Current.CancellationToken)
                                           .Where(it => it.Severity == DiagnosticSeverity.Error)
                                           .Select(it => $"{it.Id}: {it.GetMessage(CultureInfo.InvariantCulture)}")];

   static CSharpCompilation Compiling(string source) =>
      Consumer.AddSyntaxTrees(CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken));

   static string ConsumerSource(string members) =>
      $$"""
      using System;
      using System.Threading.Tasks;
      using Compze.Threading.Tasks;

      sealed class Owned(string name) : IDisposable, IAsyncDisposable
      {
         public string Name { get; } = name;
         public void Dispose() {}
         public ValueTask DisposeAsync() => default;
      }

      sealed class OwnedWithACafOfItsOwn : IDisposable, IAsyncDisposable
      {
         static readonly IAsyncDisposable NothingToDispose = new Owned("nothing");
         public void Dispose() {}
         public ValueTask DisposeAsync() => default;
         public IAsyncDisposable caf() => NothingToDispose;
      }

      static class ConsumerCode
      {
      {{members}}

         static async Task<Owned> CreatedAsync(string name)
         {
            await Task.Yield();
            return new Owned(name);
         }
      }
      """;

   /// <summary>
   /// The analyzer of the .NET SDK that reports CA2000, from the SDK's code-quality analyzers the build copies beside the specifications,<br/>
   /// and the analyzers of Compze.Threading's package, from their assembly beside the specifications: each loaded as a compiler loads it.
   /// </summary>
   static ImmutableArray<DiagnosticAnalyzer> TheUndisposedObjectWarningAndThePackagesAnalyzers()
   {
      var sdkAnalyzers = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "SdkCodeQualityAnalyzers"), "*.dll")
                                  .SelectMany(AnalyzersIn)
                                  .Where(it => it.SupportedDiagnostics.Any(diagnostic => diagnostic.Id == UndisposedObjectWarning))
                                  .ToList();
      var packagesAnalyzers = AnalyzersIn(Path.Combine(AppContext.BaseDirectory, "Compze.Threading.Analyzers.dll"));
      sdkAnalyzers.Must().HaveCount(1);
      packagesAnalyzers.Must().HaveCount(1);
      return [..sdkAnalyzers, ..packagesAnalyzers];
   }

   static IReadOnlyList<DiagnosticAnalyzer> AnalyzersIn(string assembly) =>
      new AnalyzerFileReference(assembly, new LoaderOfThisProcess()).GetAnalyzers(LanguageNames.CSharp);

   /// <summary>Loads an analyzer's assembly into this process, as a compiler host loads one into its own.</summary>
   sealed class LoaderOfThisProcess : IAnalyzerAssemblyLoader
   {
      public void AddDependencyLocation(string fullPath) {}
      public Assembly LoadFromPath(string fullPath) => Assembly.LoadFrom(fullPath);
   }
}
