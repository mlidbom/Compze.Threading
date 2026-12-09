using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Compze.Threading.Analyzers._private;

/// <summary>
/// The object a CA2000 warning says isn't disposed, as the code that creates it, where CA2000 reports the warning: <c>new X()</c>, or a<br/>
/// call that returns it, such as <c>CreatedAsync()</c> in <c>await CreatedAsync().caf()</c>.
/// </summary>
sealed class UndisposedObject
{
   readonly SyntaxNode _creation;
   readonly SemanticModel _model;
   readonly CafOfCompzeThreading _caf;

   UndisposedObject(SyntaxNode creation, SemanticModel model)
   {
      _creation = creation;
      _model = model;
      _caf = new CafOfCompzeThreading(model);
   }

   internal static UndisposedObject TheWarningIsAbout(Diagnostic warning, SuppressionAnalysisContext context)
   {
      var tree = warning.Location.SourceTree ?? throw new InvalidOperationException($"CA2000 reported a warning outside the source code: {warning}");
      var creation = tree.GetRoot(context.CancellationToken).FindNode(warning.Location.SourceSpan, getInnermostNodeForTie: true);
      return new UndisposedObject(creation, context.GetSemanticModel(tree));
   }

   /// <summary>
   /// Whether a local declaration assigns it to a local, and the next statement disposes the local by <c>await using</c> through<br/>
   /// <c>caf()</c>: <c>await using var _ = it.caf();</c> or <c>await using(it.caf())</c>. A statement between the two could leave<br/>
   /// the method without disposing it, so then it isn't.
   /// </summary>
   internal bool IsDisposedThroughCafByTheNextStatement =>
      TheDeclaratorOfTheLocalItInitializes is { Parent.Parent: LocalDeclarationStatementSyntax declaration } declarator
      && !IsPresent(declaration.UsingKeyword)
      && _model.GetDeclaredSymbol(declarator) is ILocalSymbol local
      && StatementAfter(declaration) is {} next
      && DisposesThroughCaf(next, local);

   /// <summary>
   /// Whether it is awaited through <c>caf()</c> and a <c>using</c> disposes what the await gives: a using declaration, as<br/>
   /// <c>using var it = await OpenedAsync().caf();</c>, a using statement that declares it or takes it as its resource, or the<br/>
   /// <c>await using</c> form of either.
   /// </summary>
   internal bool IsDisposedByAUsingFromAnAwaitThroughCaf =>
      TheAwaitThroughCaf is {} awaitThroughCaf
      && (IsTheResourceOfAUsingStatement(awaitThroughCaf) || IsDeclaredByAUsing(TheDeclaratorOfTheLocalItInitializes));

   /// <summary>
   /// Whether it is awaited through <c>caf()</c>, as in <c>await CreatedAsync().caf()</c>, and its method returns what the await gives:<br/>
   /// by a return statement or an expression body, directly, or as a branch of a conditional or an arm of a switch expression.
   /// </summary>
   internal bool IsReturnedFromAnAwaitThroughCaf => TheValueOfTheAwaitThroughCafAsAWhole?.Parent is IReturnOperation { Kind: OperationKind.Return };

   /// <summary>
   /// Whether it is awaited through <c>caf()</c> and assigned to a field or a property, which keeps it beyond the method:<br/>
   /// <c>_connection = await OpenedAsync().caf();</c>.
   /// </summary>
   internal bool IsStoredInAFieldOrPropertyFromAnAwaitThroughCaf =>
      TheValueOfTheAwaitThroughCafAsAWhole is { Parent: ISimpleAssignmentOperation { Target: IFieldReferenceOperation or IPropertyReferenceOperation } assignment } value
      && assignment.Value == value;

   /// <summary>
   /// What the await through <c>caf()</c> of it gives, as the expression it is part of passes it on: through conversions, as a branch of<br/>
   /// a conditional, or as an arm of a switch expression. Null when it isn't awaited through <c>caf()</c>.
   /// </summary>
   IOperation? TheValueOfTheAwaitThroughCafAsAWhole
   {
      get
      {
         var value = TheAwaitThroughCaf is {} awaitThroughCaf ? _model.GetOperation(awaitThroughCaf) : null;
         while(value?.Parent is {} parent && PassesOn(parent, value)) value = parent;
         return value;
      }
   }

   /// <summary>The declarator of the local that a declaration initializes with it: <c>it = new X()</c> in <c>var it = new X();</c>.</summary>
   VariableDeclaratorSyntax? TheDeclaratorOfTheLocalItInitializes =>
      OutermostParenthesesAround(TheAwaitThroughCaf ?? _creation).Parent is EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax declarator }
         ? declarator
         : null;

   /// <summary>The await of the <c>caf()</c> of it, when it is a task, as <c>CreatedAsync()</c> is in <c>await CreatedAsync().caf()</c>.</summary>
   AwaitExpressionSyntax? TheAwaitThroughCaf =>
      OutermostParenthesesAround(_creation) is { Parent: MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax invocation } memberAccess } receiver
      && memberAccess.Expression == receiver
      && _caf.IsCalledBy(invocation)
      && OutermostParenthesesAround(invocation).Parent is AwaitExpressionSyntax awaitThroughCaf
         ? awaitThroughCaf
         : null;

   bool DisposesThroughCaf(StatementSyntax statement, ILocalSymbol local) => statement switch
   {
      LocalDeclarationStatementSyntax { Declaration.Variables: { Count: 1 } variables } declaration
         when IsPresent(declaration.AwaitKeyword) && IsPresent(declaration.UsingKeyword) && variables[0].Initializer is {} disposed => IsCafOf(disposed.Value, local),
      UsingStatementSyntax { Expression: {} disposed } usingStatement when IsPresent(usingStatement.AwaitKeyword) => IsCafOf(disposed, local),
      _ => false
   };

   bool IsCafOf(ExpressionSyntax expression, ILocalSymbol local) =>
      WithoutParentheses(expression) is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: var receiver } } invocation
      && _caf.IsCalledBy(invocation)
      && SymbolEqualityComparer.Default.Equals(_model.GetSymbolInfo(receiver).Symbol, local);

   /// <summary>Whether <paramref name="operation"/> gives <paramref name="value"/> on as its own value, as a conversion does what it<br/>
   /// converts, unless an operator of the code's own converts it into something else.</summary>
   static bool PassesOn(IOperation operation, IOperation value) => operation switch
   {
      IConversionOperation { OperatorMethod: null } => true,
      IConditionalOperation conditional => conditional.WhenTrue == value || conditional.WhenFalse == value,
      ISwitchExpressionArmOperation arm => arm.Value == value,
      ISwitchExpressionOperation switchExpression => switchExpression.Arms.Contains(value),
      _ => false
   };

   static bool IsTheResourceOfAUsingStatement(ExpressionSyntax value) =>
      OutermostParenthesesAround(value) is { Parent: UsingStatementSyntax usingStatement } resource && usingStatement.Expression == resource;

   static bool IsDeclaredByAUsing(VariableDeclaratorSyntax? declarator) => declarator?.Parent?.Parent switch
   {
      UsingStatementSyntax => true,
      LocalDeclarationStatementSyntax declaration => IsPresent(declaration.UsingKeyword),
      _ => false
   };

   static StatementSyntax? StatementAfter(StatementSyntax statement) => statement.Parent switch
   {
      BlockSyntax block => StatementAfter(statement, block.Statements),
      SwitchSectionSyntax section => StatementAfter(statement, section.Statements),
      _ => null
   };

   static StatementSyntax? StatementAfter(StatementSyntax statement, SyntaxList<StatementSyntax> statements)
   {
      var next = statements.IndexOf(statement) + 1;
      return next < statements.Count ? statements[next] : null;
   }

   static SyntaxNode OutermostParenthesesAround(SyntaxNode node)
   {
      while(node.Parent is ParenthesizedExpressionSyntax parentheses) node = parentheses;
      return node;
   }

   static ExpressionSyntax WithoutParentheses(ExpressionSyntax expression)
   {
      while(expression is ParenthesizedExpressionSyntax parentheses) expression = parentheses.Expression;
      return expression;
   }

   static bool IsPresent(SyntaxToken keyword) => !keyword.IsKind(SyntaxKind.None);
}
