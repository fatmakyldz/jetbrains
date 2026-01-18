using System.Text.RegularExpressions;
using Demo.Core.Models;

namespace Demo.Core.Validators;

public interface ICustomerValidator
{
    ValidationResult ValidateCustomer(Customer customer);
    ValidationResult ValidateEmail(string email);
    ValidationResult ValidateTierUpgrade(CustomerTier currentTier, CustomerTier newTier, decimal totalSpent);
}

public class CustomerValidator : ICustomerValidator
{
    private static readonly Regex EmailRegex = new(
        @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$",
        RegexOptions.Compiled);

    private static readonly Dictionary<CustomerTier, decimal> TierThresholds = new()
    {
        { CustomerTier.Bronze, 0m },
        { CustomerTier.Silver, 500m },
        { CustomerTier.Gold, 2000m },
        { CustomerTier.Platinum, 10000m }
    };

    public ValidationResult ValidateCustomer(Customer customer)
    {
        var errors = new List<string>();

        var emailValidation = ValidateEmail(customer.Email);
        errors.AddRange(emailValidation.Errors);

        if (string.IsNullOrWhiteSpace(customer.FirstName))
        {
            errors.Add("First name is required.");
        }
        else if (customer.FirstName.Length < 2 || customer.FirstName.Length > 50)
        {
            errors.Add("First name must be between 2 and 50 characters.");
        }

        if (string.IsNullOrWhiteSpace(customer.LastName))
        {
            errors.Add("Last name is required.");
        }
        else if (customer.LastName.Length < 2 || customer.LastName.Length > 50)
        {
            errors.Add("Last name must be between 2 and 50 characters.");
        }

        if (!string.IsNullOrEmpty(customer.Phone))
        {
            var cleanPhone = new string(customer.Phone.Where(char.IsDigit).ToArray());
            if (cleanPhone.Length < 10 || cleanPhone.Length > 15)
            {
                errors.Add("Phone number must be between 10 and 15 digits.");
            }
        }

        if (customer.TotalSpent < 0)
        {
            errors.Add("Total spent cannot be negative.");
        }

        if (customer.OrderCount < 0)
        {
            errors.Add("Order count cannot be negative.");
        }

        return new ValidationResult(errors);
    }

    public ValidationResult ValidateEmail(string email)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(email))
        {
            errors.Add("Email is required.");
            return new ValidationResult(errors);
        }

        if (email.Length > 254)
        {
            errors.Add("Email cannot exceed 254 characters.");
        }

        if (!EmailRegex.IsMatch(email))
        {
            errors.Add("Invalid email format.");
        }

        var blockedDomains = new[] { "tempmail.com", "throwaway.com", "fakeemail.com" };
        var domain = email.Split('@').LastOrDefault()?.ToLowerInvariant();
        if (domain != null && blockedDomains.Contains(domain))
        {
            errors.Add("Temporary email addresses are not allowed.");
        }

        return new ValidationResult(errors);
    }

    public ValidationResult ValidateTierUpgrade(CustomerTier currentTier, CustomerTier newTier, decimal totalSpent)
    {
        var errors = new List<string>();

        if (newTier < currentTier)
        {
            errors.Add("Customer tier cannot be downgraded.");
            return new ValidationResult(errors);
        }

        if (newTier == currentTier)
        {
            errors.Add("Customer is already at this tier.");
            return new ValidationResult(errors);
        }

        if (!TierThresholds.TryGetValue(newTier, out var requiredSpent))
        {
            errors.Add("Invalid tier specified.");
            return new ValidationResult(errors);
        }

        if (totalSpent < requiredSpent)
        {
            errors.Add($"Insufficient total spent for {newTier} tier. " +
                      $"Required: {requiredSpent:C}, Current: {totalSpent:C}.");
        }

        return new ValidationResult(errors);
    }

    public static CustomerTier DetermineTierBySpent(decimal totalSpent)
    {
        if (totalSpent >= TierThresholds[CustomerTier.Platinum])
            return CustomerTier.Platinum;
        if (totalSpent >= TierThresholds[CustomerTier.Gold])
            return CustomerTier.Gold;
        if (totalSpent >= TierThresholds[CustomerTier.Silver])
            return CustomerTier.Silver;
        return CustomerTier.Bronze;
    }
}
