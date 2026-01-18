using Demo.Core.Models;

namespace Demo.Core.Validators;

public interface ICouponValidator
{
    ValidationResult ValidateCoupon(Coupon coupon);
    ValidationResult ValidateCouponUsage(Coupon coupon, decimal orderAmount, DateTime currentDate);
    ValidationResult ValidateCouponForOrder(Coupon coupon, Order order, DateTime currentDate);
}

public class CouponValidator : ICouponValidator
{
    private const decimal MaxPercentageDiscount = 75m;
    private const decimal MaxFixedDiscount = 500m;

    public ValidationResult ValidateCoupon(Coupon coupon)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(coupon.Code))
        {
            errors.Add("Coupon code is required.");
        }
        else
        {
            if (coupon.Code.Length < 3 || coupon.Code.Length > 20)
            {
                errors.Add("Coupon code must be between 3 and 20 characters.");
            }
            if (!coupon.Code.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'))
            {
                errors.Add("Coupon code can only contain letters, numbers, hyphens, and underscores.");
            }
        }

        if (!Enum.IsDefined(typeof(CouponType), coupon.Type))
        {
            errors.Add("Invalid coupon type.");
        }

        switch (coupon.Type)
        {
            case CouponType.Percentage:
                if (coupon.Value <= 0 || coupon.Value > MaxPercentageDiscount)
                {
                    errors.Add($"Percentage discount must be between 1% and {MaxPercentageDiscount}%.");
                }
                break;
            case CouponType.FixedAmount:
                if (coupon.Value <= 0)
                {
                    errors.Add("Fixed discount amount must be greater than zero.");
                }
                if (coupon.Value > MaxFixedDiscount)
                {
                    errors.Add($"Fixed discount cannot exceed {MaxFixedDiscount:C}.");
                }
                break;
        }

        if (coupon.ValidFrom >= coupon.ValidUntil)
        {
            errors.Add("Valid from date must be before valid until date.");
        }

        if (coupon.UsageLimit.HasValue && coupon.UsageLimit.Value <= 0)
        {
            errors.Add("Usage limit must be greater than zero.");
        }

        if (coupon.MinimumOrderAmount.HasValue && coupon.MinimumOrderAmount.Value < 0)
        {
            errors.Add("Minimum order amount cannot be negative.");
        }

        if (coupon.MaximumDiscountAmount.HasValue)
        {
            if (coupon.MaximumDiscountAmount.Value <= 0)
            {
                errors.Add("Maximum discount amount must be greater than zero.");
            }
            if (coupon.Type == CouponType.FixedAmount &&
                coupon.MaximumDiscountAmount.Value < coupon.Value)
            {
                errors.Add("Maximum discount cannot be less than the fixed discount value.");
            }
        }

        return new ValidationResult(errors);
    }

    public ValidationResult ValidateCouponUsage(Coupon coupon, decimal orderAmount, DateTime currentDate)
    {
        var errors = new List<string>();

        if (!coupon.IsActive)
        {
            errors.Add("This coupon is no longer active.");
        }

        if (currentDate < coupon.ValidFrom)
        {
            errors.Add($"This coupon is not yet valid. Valid from: {coupon.ValidFrom:d}.");
        }

        if (currentDate > coupon.ValidUntil)
        {
            errors.Add($"This coupon has expired. Expired on: {coupon.ValidUntil:d}.");
        }

        if (coupon.UsageLimit.HasValue && coupon.UsedCount >= coupon.UsageLimit.Value)
        {
            errors.Add("This coupon has reached its usage limit.");
        }

        if (coupon.MinimumOrderAmount.HasValue && orderAmount < coupon.MinimumOrderAmount.Value)
        {
            errors.Add($"Order amount must be at least {coupon.MinimumOrderAmount.Value:C} to use this coupon.");
        }

        return new ValidationResult(errors);
    }

    public ValidationResult ValidateCouponForOrder(Coupon coupon, Order order, DateTime currentDate)
    {
        var errors = new List<string>();

        var usageValidation = ValidateCouponUsage(coupon, order.SubTotal, currentDate);
        errors.AddRange(usageValidation.Errors);

        if (coupon.ApplicableCategories != null && coupon.ApplicableCategories.Any())
        {
            // This would require product category information in order items
            // For demo purposes, we'll skip this validation
        }

        return new ValidationResult(errors);
    }
}
