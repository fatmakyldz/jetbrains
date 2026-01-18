namespace Demo.Core.Services;

public interface IPricingService
{
    decimal CalculateShipping(decimal orderAmount, string country);
    decimal CalculateTax(decimal orderAmount, string country);
    decimal ApplyBulkDiscount(decimal amount, int itemCount);
}

public class PricingService : IPricingService
{
    private const decimal FreeShippingThreshold = 100m;
    private const decimal BaseShippingCost = 9.99m;
    private const decimal InternationalShippingMultiplier = 2.5m;

    private static readonly Dictionary<string, decimal> TaxRates = new()
    {
        { "TR", 18m },
        { "US", 8m },
        { "UK", 20m },
        { "DE", 19m },
        { "FR", 20m },
        { "IT", 22m },
        { "ES", 21m },
        { "NL", 21m },
        { "BE", 21m },
        { "AT", 20m },
        { "CH", 7.7m }
    };

    private static readonly HashSet<string> DomesticCountries = new() { "TR" };

    public decimal CalculateShipping(decimal orderAmount, string country)
    {
        if (orderAmount >= FreeShippingThreshold)
        {
            return 0m;
        }

        var upperCountry = country?.ToUpperInvariant() ?? "TR";
        var isInternational = !DomesticCountries.Contains(upperCountry);

        var shippingCost = BaseShippingCost;

        if (isInternational)
        {
            shippingCost *= InternationalShippingMultiplier;
        }

        // Weight-based adjustment (simplified: assume heavier orders for higher amounts)
        if (orderAmount > 50m)
        {
            shippingCost += 2.99m;
        }

        return Math.Round(shippingCost, 2);
    }

    public decimal CalculateTax(decimal orderAmount, string country)
    {
        var upperCountry = country?.ToUpperInvariant() ?? "TR";

        if (!TaxRates.TryGetValue(upperCountry, out var taxRate))
        {
            taxRate = 18m; // Default tax rate
        }

        var taxAmount = orderAmount * (taxRate / 100);
        return Math.Round(taxAmount, 2);
    }

    public decimal ApplyBulkDiscount(decimal amount, int itemCount)
    {
        if (itemCount < 3)
        {
            return 0m;
        }

        decimal discountPercentage = itemCount switch
        {
            >= 10 => 15m,
            >= 5 => 10m,
            >= 3 => 5m,
            _ => 0m
        };

        var discount = amount * (discountPercentage / 100);
        return Math.Round(discount, 2);
    }
}
