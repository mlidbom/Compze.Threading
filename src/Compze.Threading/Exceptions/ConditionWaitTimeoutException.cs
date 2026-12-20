namespace Compze.Threading.Exceptions;

///<summary>Thrown when a condition-wait operation times out before the condition becomes true.</summary>
public class ConditionWaitTimeoutException : Exception
{
   ///<summary>Wraps a prior <see cref="ConditionWaitTimeoutException"/> with additional context in <paramref name="message"/>.</summary>
   public ConditionWaitTimeoutException(ConditionWaitTimeoutException parent, string message) : base(message, innerException: parent)
   { }

   internal ConditionWaitTimeoutException() : base("Timed out waiting for condition to become true.") {}
}
