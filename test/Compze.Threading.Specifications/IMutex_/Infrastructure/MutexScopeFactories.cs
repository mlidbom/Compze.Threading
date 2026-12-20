using Compze.Threading.Interprocess;
using Compze.Threading.Specifications.TestInfrastructure;
using System.Diagnostics;

namespace Compze.Threading.Specifications.IMutex_.Infrastructure;

static class MutexScopeFactories
{
   extension(MutexScope scope)
   {
      internal IMutex OpenMutex(string name, Action? onAbandonedMutex = null) => scope switch
      {
         MutexScope.Local  => IMutex.NewLocal(name, onAbandonedMutex: onAbandonedMutex),
         MutexScope.Global => IMutex.NewGlobal(name, onAbandonedMutex: onAbandonedMutex),
         _                 => throw new UnreachableException($"{scope} is not a {nameof(MutexScope)}.")
      };
   }
}
