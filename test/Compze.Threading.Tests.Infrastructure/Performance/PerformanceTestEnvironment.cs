using System.Globalization;
using Compze.Threading.Tests.Infrastructure.SystemBX;

namespace Compze.Threading.Tests.Infrastructure.Performance;

///<summary>How this run's environment variables have <see cref="TimeAsserter"/> treat the time limits it asserts: kept as given, scaled for a slow<br/>
/// machine (<c>COMPZE_MACHINE_SLOWNESS</c>), or not asserted at all, the scenarios running as stress tests only<br/>
/// (<c>COMPZE_PERFORMANCE_TESTS_STRESS_TEST_ONLY</c>). The same variables as Compze's, so that one setting covers both repositories' runs.</summary>
static class PerformanceTestEnvironment
{
   static readonly double MachineSlowness = DetectEnvironmentPerformanceAdjustment();
   const string MachineSlownessEnvironmentVariable = "COMPZE_MACHINE_SLOWNESS";
   static double DetectEnvironmentPerformanceAdjustment()
   {
      var environmentOverride = Environment.GetEnvironmentVariable(MachineSlownessEnvironmentVariable);
      if(environmentOverride != null)
      {
         if(!double.TryParse(environmentOverride, NumberStyles.Any, CultureInfo.InvariantCulture, out var adjustment)) throw new Exception($"Environment variable {MachineSlownessEnvironmentVariable} has an invalid value. It should be parsable as a double.");

         return adjustment;
      }

      return 1.0;
   }

   public static readonly bool StressTestOnly = IsStressTestOnlyMode();
   const string StressTestOnlyEnvironmentVariable = "COMPZE_PERFORMANCE_TESTS_STRESS_TEST_ONLY";
   static bool IsStressTestOnlyMode()
   {
      var environmentOverride = Environment.GetEnvironmentVariable(StressTestOnlyEnvironmentVariable);
      return string.Equals(environmentOverride, "true", StringComparison.OrdinalIgnoreCase);
   }

   public static TimeSpan? AdjustForMachineSlowness(TimeSpan? timespan) => timespan?.MultiplyBy(MachineSlowness);
   public static void LogPerformanceTestConfiguration()
   {
      if(StressTestOnly) Console.WriteLine($"Performance tests running in stress-test-only mode (timing assertions disabled) via environment variable {StressTestOnlyEnvironmentVariable}");
      // ReSharper disable once CompareOfFloatsByEqualityOperator
      else if(MachineSlowness != 1.0) Console.WriteLine($"Adjusting allowed execution time with value {MachineSlowness} from environment variable {MachineSlownessEnvironmentVariable}");
   }
}
