using Compze.Must;
using Compze.Threading.Tests.Infrastructure.Diagnostics;
using Compze.xUnitBDD;
using Microsoft.Extensions.Time.Testing;

namespace Compze.Threading.Specifications.IMonitor_;

///<summary>Code such as an observable for each field of every object may create a great many monitors, so how much memory one costs is part of what a monitor promises.</summary>
public class Creating_a_monitor
{
   [XF] public void through_IMonitor_New_allocates_152_bytes() =>
      ManagedAllocation.BytesAllocatedBy(() => IMonitor.New()).Must().Be(152L);

   [XF] public void explicitly_choosing_the_system_clock_still_allocates_152_bytes() =>
      ManagedAllocation.BytesAllocatedBy(() => IAwaitableMonitor.New(TimeProvider.System)).Must().Be(152L);

   [XF] public void storing_a_supplied_clock_allocates_160_bytes()
   {
      var clock = new FakeTimeProvider();
      ManagedAllocation.BytesAllocatedBy(() => IAwaitableMonitor.New(clock)).Must().Be(160L);
   }

   [XF] public void through_IAwaitableMonitor_New_allocates_152_bytes() =>
      ManagedAllocation.BytesAllocatedBy(() => IAwaitableMonitor.New()).Must().Be(152L);
}
