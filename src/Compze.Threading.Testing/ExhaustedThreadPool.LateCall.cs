using System.Diagnostics;

namespace Compze.Threading.Testing;

public static partial class ExhaustedThreadPool
{
   ///<summary>A call that didn't finish in time, and what tells why. Created while the pool is still exhausted, it gives the call its timeout<br/>
   /// again before it lets the pool be released: a call that finishes meanwhile needed no thread-pool thread. Releasing the pool at once would<br/>
   /// make a slow call look as if it had needed one, above all after a diagnosis that froze the process, such as writing a dump.</summary>
   sealed class LateCall<TResult>
   {
      readonly DedicatedThreadCall<TResult> _call;
      readonly WaitTimeout _timeout;
      readonly string _poolWhenLate = ThreadPool.DescribeState();
      readonly Diagnosis? _diagnosis;
      readonly bool _finishedWithThePoolExhausted;

      internal LateCall(DedicatedThreadCall<TResult> call, WaitTimeout timeout, Func<Thread, Func<string>>? diagnose)
      {
         _call = call;
         _timeout = timeout;
         _diagnosis = diagnose is null ? null : new Diagnosis(diagnose, call.Thread);
         _finishedWithThePoolExhausted = call.TryAwaitFinish(timeout);
      }

      ///<summary>Gives the call its timeout a last time, now that the pool is released, and returns the exception that says what came of it.</summary>
      internal TimeoutException ToExceptionAfterThePoolsRelease()
      {
         var released = Stopwatch.StartNew();
         var finished = _call.TryAwaitFinish(_timeout);
         var finishedAfterRelease = released.Elapsed;
         var failure = finished ? _call.Outcome.Failure : null;

         return new TimeoutException(string.Join(Environment.NewLine, MessageLines()), failure);

         IEnumerable<string> MessageLines()
         {
            yield return Conclusion();
            if(failure is not null) yield return $"It finished by throwing a {failure.GetType().FullName}, which is the inner exception.";
            yield return $"The thread pool when the call was late: {_poolWhenLate}";
            if(_diagnosis is not null) yield return _diagnosis.Describe();
         }

         string Conclusion()
         {
            var late = $"it didn't finish within {_timeout} while the thread pool was exhausted";
            if(_finishedWithThePoolExhausted)
               return $"The call is slow, but needs no thread-pool thread: {late}, and finished after {_call.Duration.TotalMilliseconds:F0} ms with the pool still exhausted.";
            if(finished)
               return $"The call most likely needs a thread-pool thread: {late}, nor within {_timeout} more, and finished {finishedAfterRelease.TotalMilliseconds:F0} ms after the pool was released. "
                    + "Only a call slower still would do so without needing one.";
            return $"The call hasn't finished: {late}, nor within {_timeout} more, nor within {_timeout} after the pool was released.";
         }
      }
   }

   ///<summary>What the caller of <see cref="Run{TResult}"/> finds out about a late call: evidence collected while the pool is exhausted, when this<br/>
   /// is created, and described after the pool's release. A failure to do either is described in its place, since the call was late all the same.</summary>
   sealed class Diagnosis
   {
      readonly Outcome<Func<string>> _describeEvidence;
      readonly TimeSpan _collecting;

      internal Diagnosis(Func<Thread, Func<string>> diagnose, Thread callThread)
      {
         var collecting = Stopwatch.StartNew();
         _describeEvidence = Outcome<Func<string>>.Of(() => diagnose(callThread));
         _collecting = collecting.Elapsed;
      }

      internal string Describe()
      {
         var description = Outcome<string>.Of(() => _describeEvidence.Result());
         return description.Failure is {} failure
                   ? $"Diagnosing the late call failed: {failure}"
                   : $"The late call's diagnosis, whose evidence took {_collecting.TotalMilliseconds:F0} ms to collect:{Environment.NewLine}{description.Result}";
      }
   }
}
