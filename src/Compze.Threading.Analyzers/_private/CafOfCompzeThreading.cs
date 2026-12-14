using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Compze.Threading.Analyzers._private;

/// <summary>
/// Compze.Threading's <c>caf()</c>, the overloads <c>Compze.Threading.Tasks.ConfigureAwaitBX</c> declares, as the compilation of one<br/>
/// syntax tree sees them: whether a call calls one of them, or another method named <c>caf</c>.
/// </summary>
sealed class CafOfCompzeThreading
{
   readonly SemanticModel _model;
   readonly INamedTypeSymbol? _configureAwaitBX;

   internal CafOfCompzeThreading(SemanticModel model)
   {
      _model = model;
      _configureAwaitBX = model.Compilation.GetTypeByMetadataName("Compze.Threading.Tasks.ConfigureAwaitBX");
   }

   internal bool IsCalledBy(InvocationExpressionSyntax invocation) =>
      _model.GetSymbolInfo(invocation).Symbol is IMethodSymbol { Name: "caf" } method && IsDeclaredInConfigureAwaitBX(method);

   /// <summary>
   /// Whether <paramref name="method"/> is a member of <c>ConfigureAwaitBX</c>, or of one of its extension blocks, each a type within<br/>
   /// <c>ConfigureAwaitBX</c>.
   /// </summary>
   bool IsDeclaredInConfigureAwaitBX(IMethodSymbol method)
   {
      for(var type = method.ContainingType; type is not null; type = type.ContainingType)
      {
         if(SymbolEqualityComparer.Default.Equals(type, _configureAwaitBX)) return true;
      }
      return false;
   }
}
