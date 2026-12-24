namespace Compze.Threading.Testing.Specifications.WithAnExhaustedThreadPool;

///<summary>The timeouts of the calls that are late on purpose. Each such call takes all of its timeout at least once.</summary>
static class LateCallTimeout
{
   ///<summary>For a call that is late however short its timeout, in a specification that holds whenever the call finishes.</summary>
   internal static readonly WaitTimeout Short = WaitTimeout.Milliseconds(100);

   ///<summary>For a specification that holds only if the call finishes within the timeout once it can, which takes milliseconds, also on a busy<br/>
   /// machine.</summary>
   internal static readonly WaitTimeout LongEnoughToFinish = WaitTimeout.Seconds(1);
}
