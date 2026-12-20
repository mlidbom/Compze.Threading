using Compze.Must;
using Compze.Threading.Specifications.IProcessLock_.Infrastructure;
using Compze.xUnitBDD;

namespace Compze.Threading.Specifications.IProcessLock_;

///<summary>While two other threads of this process start processes over and over, this process takes and releases the lock, which no one else<br/>
/// takes, over and over, each take right after the last release.</summary>
public class When_other_threads_of_the_process_start_processes_over_and_over : ProcessLockSpecification
{
   const int Takes = 2_000;

   readonly List<int> _takesThatReturnedNull = [];

   public When_other_threads_of_the_process_start_processes_over_and_over()
   {
      using var processesStarted = ProcessesStartedOverAndOver.OnThreads(2);
      for(var take = 1; take <= Takes; take++)
      {
         using var hold = Lock.TryTake(Purpose, WaitTimeout.Zero);
         if(hold == null) _takesThatReturnedNull.Add(take);
      }
   }

   [XF] public void every_TryTake_with_a_WaitTimeout_of_zero_returned_a_hold() => _takesThatReturnedNull.Must().BeEmpty();
}
