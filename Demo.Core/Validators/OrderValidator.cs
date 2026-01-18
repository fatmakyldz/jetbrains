using Demo.Core.DTOs;
using Demo.Core.Exceptions;
using Demo.Core.Models;

namespace Demo.Core.Validators;

public interface IOrderValidator
{
    ValidationResult ValidateCreateOrderRequest(CreateOrderRequest request);
    ValidationResult ValidateShippingAddress(ShippingAddressRequest address);
    ValidationResult ValidateOrderStateTransition(OrderStatus currentStatus, OrderStatus newStatus);
    ValidationResult ValidateOrderForCancellation(Order order);
}

public class OrderValidator : IOrderValidator
{
    private static readonly HashSet<string> ValidCountries = new()
    {
        "TR", "US", "UK", "DE", "FR", "IT", "ES", "NL", "BE", "AT", "CH"
    };

    private static readonly Dictionary<OrderStatus, HashSet<OrderStatus>> AllowedTransitions = new()
    {
        { OrderStatus.Pending, new HashSet<OrderStatus> { OrderStatus.Confirmed, OrderStatus.Cancelled } },
        { OrderStatus.Confirmed, new HashSet<OrderStatus> { OrderStatus.Processing, OrderStatus.Cancelled } },
        { OrderStatus.Processing, new HashSet<OrderStatus> { OrderStatus.Shipped, OrderStatus.Cancelled } },
        { OrderStatus.Shipped, new HashSet<OrderStatus> { OrderStatus.Delivered } },
        { OrderStatus.Delivered, new HashSet<OrderStatus> { OrderStatus.Refunded } },
        { OrderStatus.Cancelled, new HashSet<OrderStatus>() },
        { OrderStatus.Refunded, new HashSet<OrderStatus>() }
    };

    public ValidationResult ValidateCreateOrderRequest(CreateOrderRequest request)
    {
        var errors = new List<string>();

        if (request.CustomerId == Guid.Empty)
        {
            errors.Add("Customer ID is required.");
        }

        if (request.Items == null || request.Items.Count == 0)
        {
            errors.Add("Order must contain at least one item.");
        }
        else
        {
            for (int i = 0; i < request.Items.Count; i++)
            {
                var item = request.Items[i];
                if (item.ProductId == Guid.Empty)
                {
                    errors.Add($"Item {i + 1}: Product ID is required.");
                }
                if (item.Quantity <= 0)
                {
                    errors.Add($"Item {i + 1}: Quantity must be greater than zero.");
                }
                if (item.Quantity > 100)
                {
                    errors.Add($"Item {i + 1}: Quantity cannot exceed 100 per item.");
                }
            }

            var duplicateProducts = request.Items
                .GroupBy(x => x.ProductId)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateProducts.Any())
            {
                errors.Add("Duplicate products found in order. Please combine quantities.");
            }
        }

        if (request.ShippingAddress == null)
        {
            errors.Add("Shipping address is required.");
        }
        else
        {
            var addressValidation = ValidateShippingAddress(request.ShippingAddress);
            errors.AddRange(addressValidation.Errors);
        }

        if (!string.IsNullOrEmpty(request.CouponCode))
        {
            if (request.CouponCode.Length < 3 || request.CouponCode.Length > 20)
            {
                errors.Add("Coupon code must be between 3 and 20 characters.");
            }
            if (!request.CouponCode.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'))
            {
                errors.Add("Coupon code contains invalid characters.");
            }
        }

        return new ValidationResult(errors);
    }

    public ValidationResult ValidateShippingAddress(ShippingAddressRequest address)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(address.FullName))
        {
            errors.Add("Full name is required.");
        }
        else if (address.FullName.Length < 2 || address.FullName.Length > 100)
        {
            errors.Add("Full name must be between 2 and 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(address.Street))
        {
            errors.Add("Street address is required.");
        }
        else if (address.Street.Length < 5 || address.Street.Length > 200)
        {
            errors.Add("Street address must be between 5 and 200 characters.");
        }

        if (string.IsNullOrWhiteSpace(address.City))
        {
            errors.Add("City is required.");
        }
        else if (address.City.Length < 2 || address.City.Length > 100)
        {
            errors.Add("City must be between 2 and 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(address.PostalCode))
        {
            errors.Add("Postal code is required.");
        }
        else if (!IsValidPostalCode(address.PostalCode, address.Country))
        {
            errors.Add("Invalid postal code format for the specified country.");
        }

        if (string.IsNullOrWhiteSpace(address.Country))
        {
            errors.Add("Country is required.");
        }
        else if (!ValidCountries.Contains(address.Country.ToUpperInvariant()))
        {
            errors.Add($"Shipping to '{address.Country}' is not supported.");
        }

        if (!string.IsNullOrEmpty(address.Phone))
        {
            var cleanPhone = new string(address.Phone.Where(char.IsDigit).ToArray());
            if (cleanPhone.Length < 10 || cleanPhone.Length > 15)
            {
                errors.Add("Phone number must be between 10 and 15 digits.");
            }
        }

        return new ValidationResult(errors);
    }

    public ValidationResult ValidateOrderStateTransition(OrderStatus currentStatus, OrderStatus newStatus)
    {
        var errors = new List<string>();

        if (currentStatus == newStatus)
        {
            errors.Add($"Order is already in '{currentStatus}' status.");
            return new ValidationResult(errors);
        }

        if (!AllowedTransitions.TryGetValue(currentStatus, out var allowedStates))
        {
            errors.Add($"Unknown order status: {currentStatus}");
            return new ValidationResult(errors);
        }

        if (!allowedStates.Contains(newStatus))
        {
            errors.Add($"Cannot transition from '{currentStatus}' to '{newStatus}'.");
        }

        return new ValidationResult(errors);
    }

    public ValidationResult ValidateOrderForCancellation(Order order)
    {
        var errors = new List<string>();

        if (order.Status == OrderStatus.Shipped)
        {
            errors.Add("Cannot cancel an order that has already been shipped.");
        }
        else if (order.Status == OrderStatus.Delivered)
        {
            errors.Add("Cannot cancel a delivered order. Please request a refund instead.");
        }
        else if (order.Status == OrderStatus.Cancelled)
        {
            errors.Add("Order is already cancelled.");
        }
        else if (order.Status == OrderStatus.Refunded)
        {
            errors.Add("Order has already been refunded.");
        }

        return new ValidationResult(errors);
    }

    private bool IsValidPostalCode(string postalCode, string country)
    {
        var upperCountry = country?.ToUpperInvariant() ?? "";

        return upperCountry switch
        {
            "TR" => postalCode.Length == 5 && postalCode.All(char.IsDigit),
            "US" => (postalCode.Length == 5 || postalCode.Length == 10) &&
                    postalCode.Replace("-", "").All(char.IsDigit),
            "UK" => postalCode.Length >= 5 && postalCode.Length <= 8,
            "DE" => postalCode.Length == 5 && postalCode.All(char.IsDigit),
            _ => postalCode.Length >= 3 && postalCode.Length <= 10
        };
    }
}

public class ValidationResult
{
    public bool IsValid => !Errors.Any();
    public List<string> Errors { get; }

    public ValidationResult(List<string> errors)
    {
        Errors = errors ?? new List<string>();
    }

    public static ValidationResult Success() => new(new List<string>());

    public void ThrowIfInvalid()
    {
        if (!IsValid)
        {
            throw new ValidationException(Errors);
        }
    }
}
