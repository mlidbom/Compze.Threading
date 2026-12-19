using Xunit;

namespace Compze.Threading.Tests.Infrastructure;

///<summary>Where the harness reports what a specification's run should show but not fail on, such as a timing assertion's tries: the<br/>
/// output of the test running now, which the test's result carries, or the console when no test is running, as while a fixture is created.</summary>
///<remarks>It stands in for the logging of Compze's harness, which sent the same lines to the running test's output through Serilog.</remarks>
static class CurrentTestOutput
{
   ///<summary>Writes <paramref name="line"/> to the running test's output, or to the console when no test is running.</summary>
   internal static void WriteLine(string line)
   {
      if(TestContext.Current.TestOutputHelper is {} testOutput) testOutput.WriteLine(line);
      else Console.WriteLine(line);
   }
}
