using System.Runtime.ExceptionServices;

namespace Compze.Threading.Testing;

public static partial class ExhaustedThreadPool
{
   ///<summary>What a function returned, or the exception it threw.</summary>
   sealed class Outcome<TResult>
   {
      readonly TResult _result = default!;
      readonly ExceptionDispatchInfo? _failure;

      Outcome(TResult result) => _result = result;
      Outcome(Exception failure) => _failure = ExceptionDispatchInfo.Capture(failure);

      internal static Outcome<TResult> Of(Func<TResult> function)
      {
         try
         {
            return new Outcome<TResult>(function());
         }
#pragma warning disable CA1031 // The exception is the function's outcome: Result throws it, and Failure returns it.
         catch(Exception failure)
#pragma warning restore CA1031
         {
            return new Outcome<TResult>(failure);
         }
      }

      ///<summary>What the function returned. Throws what it threw, with its original stack trace.</summary>
      internal TResult Result
      {
         get
         {
            _failure?.Throw();
            return _result;
         }
      }

      ///<summary>What the function threw, or null if it returned.</summary>
      internal Exception? Failure => _failure?.SourceException;
   }
}
