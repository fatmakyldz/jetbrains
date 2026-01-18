using Demo.Core.Exceptions;
using Demo.Core.Models;
using Demo.Core.Repositories;

namespace Demo.Core.Services;

public interface IInventoryService
{
    Task<bool> CheckAvailabilityAsync(Guid productId, int requestedQuantity);
    Task<Dictionary<Guid, int>> CheckBulkAvailabilityAsync(Dictionary<Guid, int> productQuantities);
    Task ReserveStockAsync(Guid productId, int quantity);
    Task ReleaseStockAsync(Guid productId, int quantity);
    Task<InventoryReport> GenerateInventoryReportAsync();
}

public class InventoryService : IInventoryService
{
    private readonly IProductRepository _productRepository;
    private const int LowStockThreshold = 10;
    private const int CriticalStockThreshold = 3;

    public InventoryService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<bool> CheckAvailabilityAsync(Guid productId, int requestedQuantity)
    {
        if (requestedQuantity <= 0)
        {
            throw new ValidationException("Requested quantity must be greater than zero.");
        }

        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            throw new EntityNotFoundException("Product", productId.ToString());
        }

        return product.IsActive && product.StockQuantity >= requestedQuantity;
    }

    public async Task<Dictionary<Guid, int>> CheckBulkAvailabilityAsync(Dictionary<Guid, int> productQuantities)
    {
        var unavailableProducts = new Dictionary<Guid, int>();

        foreach (var (productId, requestedQuantity) in productQuantities)
        {
            var product = await _productRepository.GetByIdAsync(productId);

            if (product == null || !product.IsActive)
            {
                unavailableProducts[productId] = 0;
            }
            else if (product.StockQuantity < requestedQuantity)
            {
                unavailableProducts[productId] = product.StockQuantity;
            }
        }

        return unavailableProducts;
    }

    public async Task ReserveStockAsync(Guid productId, int quantity)
    {
        if (quantity <= 0)
        {
            throw new ValidationException("Reserve quantity must be greater than zero.");
        }

        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            throw new EntityNotFoundException("Product", productId.ToString());
        }

        if (product.StockQuantity < quantity)
        {
            throw new InsufficientStockException(productId, quantity, product.StockQuantity);
        }

        await _productRepository.UpdateStockAsync(productId, -quantity);
    }

    public async Task ReleaseStockAsync(Guid productId, int quantity)
    {
        if (quantity <= 0)
        {
            throw new ValidationException("Release quantity must be greater than zero.");
        }

        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            throw new EntityNotFoundException("Product", productId.ToString());
        }

        await _productRepository.UpdateStockAsync(productId, quantity);
    }

    public async Task<InventoryReport> GenerateInventoryReportAsync()
    {
        var allProducts = (await _productRepository.GetAllAsync()).ToList();
        var activeProducts = allProducts.Where(p => p.IsActive).ToList();

        var lowStockProducts = activeProducts
            .Where(p => p.StockQuantity <= LowStockThreshold && p.StockQuantity > CriticalStockThreshold)
            .ToList();

        var criticalStockProducts = activeProducts
            .Where(p => p.StockQuantity <= CriticalStockThreshold)
            .ToList();

        var outOfStockProducts = activeProducts
            .Where(p => p.StockQuantity == 0)
            .ToList();

        var totalInventoryValue = activeProducts.Sum(p => p.Price * p.StockQuantity);

        var inventoryByCategory = activeProducts
            .GroupBy(p => p.Category)
            .ToDictionary(
                g => g.Key,
                g => new CategoryInventory
                {
                    ProductCount = g.Count(),
                    TotalStock = g.Sum(p => p.StockQuantity),
                    TotalValue = g.Sum(p => p.Price * p.StockQuantity)
                });

        return new InventoryReport
        {
            TotalProducts = allProducts.Count,
            ActiveProducts = activeProducts.Count,
            TotalInventoryValue = totalInventoryValue,
            LowStockProducts = lowStockProducts.Select(p => new ProductStockInfo
            {
                ProductId = p.Id,
                ProductName = p.Name,
                SKU = p.SKU,
                CurrentStock = p.StockQuantity,
                Status = StockStatus.Low
            }).ToList(),
            CriticalStockProducts = criticalStockProducts.Select(p => new ProductStockInfo
            {
                ProductId = p.Id,
                ProductName = p.Name,
                SKU = p.SKU,
                CurrentStock = p.StockQuantity,
                Status = p.StockQuantity == 0 ? StockStatus.OutOfStock : StockStatus.Critical
            }).ToList(),
            OutOfStockCount = outOfStockProducts.Count,
            InventoryByCategory = inventoryByCategory,
            GeneratedAt = DateTime.UtcNow
        };
    }
}

public class InventoryReport
{
    public int TotalProducts { get; set; }
    public int ActiveProducts { get; set; }
    public decimal TotalInventoryValue { get; set; }
    public List<ProductStockInfo> LowStockProducts { get; set; } = new();
    public List<ProductStockInfo> CriticalStockProducts { get; set; } = new();
    public int OutOfStockCount { get; set; }
    public Dictionary<ProductCategory, CategoryInventory> InventoryByCategory { get; set; } = new();
    public DateTime GeneratedAt { get; set; }
}

public class ProductStockInfo
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public StockStatus Status { get; set; }
}

public class CategoryInventory
{
    public int ProductCount { get; set; }
    public int TotalStock { get; set; }
    public decimal TotalValue { get; set; }
}

public enum StockStatus
{
    Available,
    Low,
    Critical,
    OutOfStock
}
