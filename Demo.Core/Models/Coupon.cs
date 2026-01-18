namespace Demo.Core.Models;

public class Coupon
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public CouponType Type { get; set; }
    public decimal Value { get; set; }
    public decimal? MinimumOrderAmount { get; set; }
    public decimal? MaximumDiscountAmount { get; set; }
    public int? UsageLimit { get; set; }
    public int UsedCount { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidUntil { get; set; }
    public bool IsActive { get; set; }
    public List<ProductCategory>? ApplicableCategories { get; set; }

    public bool IsValid(DateTime currentDate)
    {
        return IsActive &&
               currentDate >= ValidFrom &&
               currentDate <= ValidUntil &&
               (!UsageLimit.HasValue || UsedCount < UsageLimit.Value);
    }

    public decimal CalculateDiscount(decimal orderAmount)
    {
        if (!IsActive) return 0;

        decimal discount = Type switch
        {
            CouponType.Percentage => orderAmount * (Value / 100),
            CouponType.FixedAmount => Value,
            CouponType.FreeShipping => 0,
            _ => 0
        };

        if (MaximumDiscountAmount.HasValue && discount > MaximumDiscountAmount.Value)
        {
            discount = MaximumDiscountAmount.Value;
        }

        return discount;
    }
}

public enum CouponType
{
    Percentage,
    FixedAmount,
    FreeShipping
}
