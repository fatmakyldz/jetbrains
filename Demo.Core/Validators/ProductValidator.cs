using Demo.Core.Models;

namespace Demo.Core.Validators;

public interface IProductValidator
{
    ValidationResult ValidateProduct(Product product);
    ValidationResult ValidatePriceUpdate(decimal currentPrice, decimal newPrice);
    ValidationResult ValidateStockUpdate(int currentStock, int adjustment);
}

public class ProductValidator : IProductValidator
{
    private const decimal MinPrice = 0.01m;
    private const decimal MaxPrice = 1_000_000m;
    private const int MaxStockQuantity = 100_000;
    private const decimal MaxPriceIncreasePercentage = 50m;

    public ValidationResult ValidateProduct(Product product)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(product.Name))
        {
            errors.Add("Product name is required.");
        }
        else
        {
            if (product.Name.Length < 2)
            {
                errors.Add("Product name must be at least 2 characters.");
            }
            if (product.Name.Length > 200)
            {
                errors.Add("Product name cannot exceed 200 characters.");
            }
        }

        if (string.IsNullOrWhiteSpace(product.SKU))
        {
            errors.Add("SKU is required.");
        }
        else
        {
            if (!IsValidSku(product.SKU))
            {
                errors.Add("SKU must be alphanumeric with optional hyphens (e.g., 'PROD-001').");
            }
        }

        if (product.Price < MinPrice)
        {
            errors.Add($"Price must be at least {MinPrice:C}.");
        }
        if (product.Price > MaxPrice)
        {
            errors.Add($"Price cannot exceed {MaxPrice:C}.");
        }

        if (product.StockQuantity < 0)
        {
            errors.Add("Stock quantity cannot be negative.");
        }
        if (product.StockQuantity > MaxStockQuantity)
        {
            errors.Add($"Stock quantity cannot exceed {MaxStockQuantity:N0}.");
        }

        if (!Enum.IsDefined(typeof(ProductCategory), product.Category))
        {
            errors.Add("Invalid product category.");
        }

        return new ValidationResult(errors);
    }

    public ValidationResult ValidatePriceUpdate(decimal currentPrice, decimal newPrice)
    {
        var errors = new List<string>();

        if (newPrice < MinPrice)
        {
            errors.Add($"New price must be at least {MinPrice:C}.");
        }

        if (newPrice > MaxPrice)
        {
            errors.Add($"New price cannot exceed {MaxPrice:C}.");
        }

        if (currentPrice > 0 && newPrice > currentPrice)
        {
            var increasePercentage = ((newPrice - currentPrice) / currentPrice) * 100;
            if (increasePercentage > MaxPriceIncreasePercentage)
            {
                errors.Add($"Price increase cannot exceed {MaxPriceIncreasePercentage}% at once. " +
                          $"Current: {currentPrice:C}, Attempted: {newPrice:C} ({increasePercentage:F1}% increase).");
            }
        }

        return new ValidationResult(errors);
    }

    public ValidationResult ValidateStockUpdate(int currentStock, int adjustment)
    {
        var errors = new List<string>();

        var newStock = currentStock + adjustment;

        if (newStock < 0)
        {
            errors.Add($"Stock cannot go negative. Current: {currentStock}, Adjustment: {adjustment}.");
        }

        if (newStock > MaxStockQuantity)
        {
            errors.Add($"Stock cannot exceed {MaxStockQuantity:N0}. " +
                      $"Current: {currentStock}, Adjustment: {adjustment}.");
        }

        if (Math.Abs(adjustment) > 10000)
        {
            errors.Add("Stock adjustment cannot exceed 10,000 units at once.");
        }

        return new ValidationResult(errors);
    }

    private bool IsValidSku(string sku)
    {
        if (sku.Length < 3 || sku.Length > 50)
            return false;

        return sku.All(c => char.IsLetterOrDigit(c) || c == '-');
    }
}
