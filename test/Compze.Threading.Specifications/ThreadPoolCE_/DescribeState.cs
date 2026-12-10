using Compze.Must;
using Compze.xUnitBDD;

namespace Compze.Threading.Specifications.ThreadPoolCE_;

///<summary><see cref="ThreadPoolCE"/>'s <c>ThreadPool.DescribeState()</c>: the thread pool's state in one line, for the message of a wait<br/>
/// that timed out.</summary>
public class DescribeState
{
   [XF] public void fits_on_one_line() => ThreadPool.DescribeState().Must().NotContain("\n");

   [XF] public void names_the_threads_and_the_work_items_pending_and_completed()
   {
      var description = ThreadPool.DescribeState();
      description.Must().Contain(" threads, ");
      description.Must().Contain(" pending work items, ");
      description.Must().Contain(" completed work items; ");
   }

   [XF] public void names_the_limits_on_worker_threads_and_how_many_are_free()
   {
      ThreadPool.GetMinThreads(out var minimum, out _);
      ThreadPool.GetMaxThreads(out var maximum, out _);
      ThreadPool.DescribeState().Must().Contain($"worker threads: minimum {minimum}, maximum {maximum}, free ");
   }

   [XF] public void names_the_limit_on_IO_threads_and_how_many_are_free()
   {
      ThreadPool.GetMaxThreads(out _, out var maximum);
      ThreadPool.DescribeState().Must().Contain($"IO threads: maximum {maximum}, free ");
   }

   [XF] public void names_the_processor_count() => ThreadPool.DescribeState().Must().Contain($"processor count {Environment.ProcessorCount}");
}
