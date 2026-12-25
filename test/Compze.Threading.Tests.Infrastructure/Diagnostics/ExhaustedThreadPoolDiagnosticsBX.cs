using Compze.Threading.Testing;

namespace Compze.Threading.Tests.Infrastructure.Diagnostics;

///<summary>Runs of <see cref="ExhaustedThreadPool"/> that leave the evidence of why a call was late: where its thread waited meanwhile, read<br/>
/// from a <see cref="TestProcessDump"/>.</summary>
public static class ExhaustedThreadPoolDiagnosticsBX
{
   //refactor: Rename to ExhaustedThreadPoolDiagnosticsExtensions: BX marks extensions of another library's type, and ExhaustedThreadPool is ours.
   extension(ExhaustedThreadPool)
   {
      ///<summary>Like <see cref="ExhaustedThreadPool.Run{TResult}"/>, except that when <paramref name="call"/> is late it writes a<br/>
      /// <see cref="TestProcessDump"/> while the thread pool is still exhausted, and the <see cref="TimeoutException"/>'s message says where the<br/>
      /// call's thread waited then.</summary>
      public static TResult RunDumpingTheProcessOnTimeout<TResult>(Func<TResult> call, WaitTimeout? timeout = null) => ExhaustedThreadPool.Run(call, timeout, DumpTheProcess);

      ///<summary>Like <see cref="RunDumpingTheProcessOnTimeout{TResult}"/>, for a call that returns nothing.</summary>
      public static void RunDumpingTheProcessOnTimeout(Action call, WaitTimeout? timeout = null) => ExhaustedThreadPool.Run(call, timeout, DumpTheProcess);
   }

   ///<summary>Writes the dump, and returns what reads the stack of <paramref name="callThread"/> from it. The stack can be read only once the<br/>
   /// pool is released: on Windows, ClrMD waits for a task while it reads a dump's threads, which never runs while the pool is exhausted.</summary>
   ///<remarks>The dump is deleted once read: at about a hundred megabytes for each late call, the dumps of a run with many would swamp the<br/>
   /// folder CI uploads.</remarks>
   static Func<string> DumpTheProcess(Thread callThread)
   {
      var dump = TestProcessDump.Write("a call late with the thread pool exhausted");
      return () =>
      {
         var stack = TestProcessDump.ManagedStackOfTheThreadIn(dump, callThread.ManagedThreadId);
         dump.Delete();
         return $"Where the call's thread waited:{Environment.NewLine}{stack}";
      };
   }
}
