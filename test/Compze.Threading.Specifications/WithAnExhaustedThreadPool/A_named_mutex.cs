using Compze.Must;
using Compze.Threading.Testing;
using Compze.Threading.Tests.Infrastructure.Diagnostics;
using Compze.Threading.Specifications.TestInfrastructure;
using Compze.Threading.Specifications.IMutex_.Infrastructure;
using Compze.Threading.Tests.Infrastructure;
using Xunit;
using Compze.Threading.Tests.Infrastructure.FileSystem;

namespace Compze.Threading.Specifications.WithAnExhaustedThreadPool;

[Collection(nameof(NonParallelCollection))]
public class A_named_mutex : UniversalTestBase
{
   readonly TemporaryDirectory _directory = new();
   protected override void DisposeInternal() => _directory.Dispose();

   [NamedMutexMatrix] public void opening_and_disposing_a_mutex_completes() => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
      NamedMutexMatrixAttribute.Open(_directory.Directory.Name, _directory.Directory).Dispose());

   [MutexScopeMatrix] public void TryTakeLock_takes_a_free_mutex() => ExhaustedThreadPool.RunDumpingTheProcessOnTimeout(() =>
   {
      using var mutex = MutexScopeMatrixAttribute.Current.OpenMutex(_directory.Directory.Name);
      using var hold = mutex.TryTakeLock(LockTimeout.Zero);
      hold.Must().NotBeNull();
   });
}
