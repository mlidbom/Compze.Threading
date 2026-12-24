using Compze.Must;
using Compze.Threading.Tests.Infrastructure;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Testing.Specifications.WithAnExhaustedThreadPool;

[Collection(nameof(NonParallelCollection))]
public class The_thread_pools_limits
{
   ///<summary>Neither the pool's defaults nor the limits of an exhausted pool, whose minimum and maximum are the same.</summary>
   static readonly ThreadPoolLimits UnusualLimits = new(minimum: 1, maximum: Environment.ProcessorCount + 123);

   [XF] public void are_what_they_were_after_a_call_that_returned() => AreWhatTheyWereAfter(() => ExhaustedThreadPool.Run(() => {}));

   [XF] public void are_what_they_were_after_a_call_that_threw() =>
      AreWhatTheyWereAfter(() => Invoking(() => ExhaustedThreadPool.Run(Fail)).Must().Throw<IntentionalSpecificationException>());

   [XF] public void are_what_they_were_after_a_late_call() =>
      AreWhatTheyWereAfter(() => Invoking(() => ExhaustedThreadPool.Run(() => new QueuedWorkItem().AwaitRun(), LateCallTimeout.Short)).Must().Throw<TimeoutException>());

   static void AreWhatTheyWereAfter(Action run) => UnusualLimits.ApplyDuring(() =>
   {
      run();
      ThreadPoolLimits.Current.Must().DeepEqual(UnusualLimits);
   });

   static void Fail() => throw new IntentionalSpecificationException();
}
