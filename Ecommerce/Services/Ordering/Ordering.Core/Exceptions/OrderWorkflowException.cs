namespace Ordering.Core.Exceptions
{
    public class OrderWorkflowException : Exception
    {
        public OrderWorkflowException(string message)
            : base(message)
        {
        }
    }
}