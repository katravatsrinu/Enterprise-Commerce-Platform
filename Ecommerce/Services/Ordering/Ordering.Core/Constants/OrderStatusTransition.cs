using Ordering.Core.Entities;

namespace Ordering.Core.Constants
{
    public static class OrderStatusTransition
    {
        public static bool CanTransition(
            OrderStatus currentStatus,
            OrderStatus newStatus)
        {
            // Repeating the current status is allowed.
            if (currentStatus == newStatus)
            {
                return true;
            }

            // Define the permitted business transitions.
            return (currentStatus, newStatus) switch
            {
                // Only the payment workflow should execute
                // these two transitions.
                (OrderStatus.Pending,
                    OrderStatus.Processing) => true,

                (OrderStatus.Pending,
                    OrderStatus.Cancelled) => true,

                // Fulfilment workflow transitions.
                (OrderStatus.Processing,
                    OrderStatus.Shipped) => true,

                (OrderStatus.Shipped,
                    OrderStatus.Delivered) => true,

                // All other transitions are prohibited.
                _ => false
            };
        }

        public static bool CanManuallyTransition(
            OrderStatus currentStatus,
            OrderStatus newStatus)
        {
            // Manual updates cannot confirm or cancel payment.
            if (currentStatus == OrderStatus.Pending &&
                currentStatus != newStatus)
            {
                return false;
            }

            return CanTransition(
                currentStatus,
                newStatus);
        }
    }
}