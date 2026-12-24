using System.Reflection;
using Compze.Must;
using Compze.Threading.Testing;
using Compze.Threading.Tests.CodePolicies.Infrastructure;
using Compze.Threading.Tests.Infrastructure.Diagnostics;
using Compze.xUnitBDD;

namespace Compze.Threading.Tests.CodePolicies;

///<summary>Keeps every specification that exhausts the thread pool, with <see cref="ExhaustedThreadPool"/>, in the one namespace of its<br/>
/// test project for them, the project's root namespace and <c>.WithAnExhaustedThreadPool</c>, and every specification there exhausting it.<br/>
/// So that namespace lists every guard of a synchronous call against a busy thread pool, and the table in the README.md of<br/>
/// Compze.Threading.Specifications' is the checklist of what is guarded: Magnus, 2026-12-03, topic 352e23b283c74c5db1eddb71e9ad59b5,<br/>
/// wants them "findable and auditable without archaeology". Compze.Threading.Testing.Specifications' specifies <see cref="ExhaustedThreadPool"/><br/>
/// itself.</summary>
///<remarks>How: it reads the compiled IL of the test projects. A specification exhausts the pool when its body, or what it calls in the test<br/>
/// projects, lambdas and local functions included, calls <see cref="ExhaustedThreadPool"/>, directly or through<br/>
/// <see cref="ExhaustedThreadPoolDiagnosticsBX"/>.</remarks>
public static class ExhaustedThreadPoolNamespacePolicy
{
   const string NamespaceOfTheSpecificationsThatExhaustThePool = "WithAnExhaustedThreadPool";

   ///<summary>How deep it follows the calls of a specification through the test projects' own methods: a specification calls a helper<br/>
   /// of its class, which exhausts the pool in a lambda, or not at all.</summary>
   const int CallDepthFollowed = 6;

   [XF] public static void No_test_project_exhausts_the_thread_pool_outside_its_WithAnExhaustedThreadPool_namespace() =>
      MethodsOfTheTestProjects(type => !IsInTheNamespaceOfTheSpecificationsThatExhaustThePool(type))
        .Where(method => method.MethodsItsBodyCalls().Any(ExhaustsThePool))
        .Select(method => $"{method.TypeAndMemberItWasWrittenIn()} exhausts the thread pool outside {method.DeclaringType!.Assembly.GetName().Name}.{NamespaceOfTheSpecificationsThatExhaustThePool}")
        .Distinct()
        .Order(StringComparer.Ordinal)
        .Must().SequenceEqual([]);

   [XF] public static void Every_specification_in_a_WithAnExhaustedThreadPool_namespace_exhausts_the_thread_pool()
   {
      var specifications = MethodsOfTheTestProjects(IsInTheNamespaceOfTheSpecificationsThatExhaustThePool).Where(IsASpecification).ToList();
      specifications.Must().NotBeEmpty();
      specifications.Where(specification => !Reaches(specification, ExhaustsThePool))
                    .Select(specification => $"{specification.DeclaringType!.FullName}.{specification.Name} doesn't exhaust the thread pool")
                    .Order(StringComparer.Ordinal)
                    .Must().SequenceEqual([]);
   }

   static bool IsInTheNamespaceOfTheSpecificationsThatExhaustThePool(Type type) =>
      type.Namespace == $"{type.Assembly.GetName().Name}.{NamespaceOfTheSpecificationsThatExhaustThePool}";

   static bool ExhaustsThePool(MethodBase method) =>
      method.DeclaringType == typeof(ExhaustedThreadPool) || method.DeclaringType == typeof(ExhaustedThreadPoolDiagnosticsBX);

   ///<summary>Whether <paramref name="method"/> is a fact or a theory of xUnit, by an attribute derived from its <c>FactAttribute</c>, which<br/>
   /// the test projects of xUnit 2 and of xUnit 3 each have of their own.</summary>
   static bool IsASpecification(MethodBase method) => method.GetCustomAttributes(inherit: false).Any(attribute => IsOrDerivesFromXunitsFactAttribute(attribute.GetType()));

   static bool IsOrDerivesFromXunitsFactAttribute(Type? type) => type != null && (type.FullName == "Xunit.FactAttribute" || IsOrDerivesFromXunitsFactAttribute(type.BaseType));

   const BindingFlags DeclaredByTheType = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

   ///<summary>Every method and constructor declared by the types of the test projects that <paramref name="isIncluded"/>, but<br/>
   /// Compze.Threading.Tests.Infrastructure's, which declares <see cref="ExhaustedThreadPoolDiagnosticsBX"/>.</summary>
   static IEnumerable<MethodBase> MethodsOfTheTestProjects(Func<Type, bool> isIncluded)
   {
      AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();
      return AppDomain.CurrentDomain.AllAssembliesOfThisRepository()
                      .Where(IsATestProjectThatMayExhaustThePool)
                      .SelectMany(assembly => assembly.GetTypes())
                      .Where(isIncluded)
                      .SelectMany(type => type.GetMethods(DeclaredByTheType).Concat<MethodBase>(type.GetConstructors(DeclaredByTheType)));
   }

   static bool IsATestProjectThatMayExhaustThePool(Assembly assembly) =>
      ThisRepository.IsTestProject(assembly.GetName().Name!) && assembly != typeof(ExhaustedThreadPoolDiagnosticsBX).Assembly;

   ///<summary>Whether <paramref name="method"/>, or a method of the test projects that it calls, to <see cref="CallDepthFollowed"/> calls<br/>
   /// deep, calls a method that <paramref name="isTheTarget"/>.</summary>
   static bool Reaches(MethodBase method, Func<MethodBase, bool> isTheTarget)
   {
      var visited = new HashSet<MethodBase>();
      var current = new List<MethodBase> { method };
      for(var depth = 0; depth < CallDepthFollowed && current.Count > 0; depth++)
      {
         var called = current.Where(visited.Add).SelectMany(it => it.MethodsItsBodyCalls()).ToList();
         if(called.Any(isTheTarget)) return true;
         current = [..called.Where(it => it.DeclaringType is {} declaringType && IsATestProjectThatMayExhaustThePool(declaringType.Assembly))];
      }

      return false;
   }
}
