namespace Demo.Core.Exceptions;

public class DomainException : Exception
{
    public string ErrorCode { get; }

    public DomainException(string message, string errorCode = "DOMAIN_ERROR")
        : base(message)
    {
        ErrorCode = errorCode;
    }
}

public class ValidationException : DomainException
{
    public List<string> Errors { get; }

    public ValidationException(string message, List<string>? errors = null)
        : base(message, "VALIDATION_ERROR")
    {
        Errors = errors ?? new List<string>();
    }

    public ValidationException(List<string> errors)
        : base("Validation failed", "VALIDATION_ERROR")
    {
        Errors = errors;
    }
}

public class EntityNotFoundException : DomainException
{
    public string EntityType { get; }
    public string EntityId { get; }

    public EntityNotFoundException(string entityType, string entityId)
        : base($"{entityType} with ID '{entityId}' was not found.", "NOT_FOUND")
    {
        EntityType = entityType;
        EntityId = entityId;
    }
}

public class InsufficientStockException : DomainException
{
    public Guid ProductId { get; }
    public int RequestedQuantity { get; }
    public int AvailableQuantity { get; }

    public InsufficientStockException(Guid productId, int requested, int available)
        : base($"Insufficient stock for product. Requested: {requested}, Available: {available}", "INSUFFICIENT_STOCK")
    {
        ProductId = productId;
        RequestedQuantity = requested;
        AvailableQuantity = available;
    }
}

public class InvalidOrderStateException : DomainException
{
    public string CurrentState { get; }
    public string AttemptedAction { get; }

    public InvalidOrderStateException(string currentState, string attemptedAction)
        : base($"Cannot {attemptedAction} order in '{currentState}' state.", "INVALID_ORDER_STATE")
    {
        CurrentState = currentState;
        AttemptedAction = attemptedAction;
    }
}

public class CouponNotValidException : DomainException
{
    public string CouponCode { get; }
    public string Reason { get; }

    public CouponNotValidException(string couponCode, string reason)
        : base($"Coupon '{couponCode}' is not valid: {reason}", "INVALID_COUPON")
    {
        CouponCode = couponCode;
        Reason = reason;
    }
}

public class CustomerNotActiveException : DomainException
{
    public Guid CustomerId { get; }

    public CustomerNotActiveException(Guid customerId)
        : base($"Customer with ID '{customerId}' is not active.", "CUSTOMER_NOT_ACTIVE")
    {
        CustomerId = customerId;
    }
}
