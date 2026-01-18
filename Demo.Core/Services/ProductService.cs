using Demo.Core.Exceptions;
using Demo.Core.Models;
using Demo.Core.Repositories;
using Demo.Core.Validators;

namespace Demo.Core.Services;

public interface IProductService
{
    Task<Product> CreateProductAsync(string name, string sku, decimal price, int stockQuantity, ProductCategory category);
    Task<Product> GetProductByIdAsync(Guid productId);
    Task<Product> GetProductBySkuAsync(string sku);
    Task<IEnumerable<Product>> GetAllProductsAsync();
    Task<IEnumerable<Product>> GetProductsByCategoryAsync(ProductCategory category);
    Task<Product> UpdatePriceAsync(Guid productId, decimal newPrice);
    Task<Product> UpdateStockAsync(Guid productId, int adjustment);
    Task<Product> ActivateProductAsync(Guid productId);
    Task<Product> DeactivateProductAsync(Guid productId);
    Task<IEnumerable<Product>> GetLowStockProductsAsync(int threshold = 10);
}

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly IProductValidator _productValidator;

    public ProductService(IProductRepository productRepository, IProductValidator productValidator)
    {
        _productRepository = productRepository;
        _productValidator = productValidator;
    }

    public async Task<Product> CreateProductAsync(string name, string sku, decimal price, int stockQuantity, ProductCategory category)
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            SKU = sku.Trim().ToUpperInvariant(),
            Price = price,
            StockQuantity = stockQuantity,
            Category = category,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var validation = _productValidator.ValidateProduct(product);
        validation.ThrowIfInvalid();

        var existingProduct = await _productRepository.GetBySkuAsync(product.SKU);
        if (existingProduct != null)
        {
            throw new DomainException($"A product with SKU '{sku}' already exists.", "DUPLICATE_SKU");
        }

        await _productRepository.AddAsync(product);

        return product;
    }

    public async Task<Product> GetProductByIdAsync(Guid productId)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            throw new EntityNotFoundException("Product", productId.ToString());
        }
        return product;
    }

    public async Task<Product> GetProductBySkuAsync(string sku)
    {
        var normalizedSku = sku.Trim().ToUpperInvariant();
        var product = await _productRepository.GetBySkuAsync(normalizedSku);
        if (product == null)
        {
            throw new EntityNotFoundException("Product", sku);
        }
        return product;
    }

    public async Task<IEnumerable<Product>> GetAllProductsAsync()
    {
        return await _productRepository.GetAllAsync();
    }

    public async Task<IEnumerable<Product>> GetProductsByCategoryAsync(ProductCategory category)
    {
        return await _productRepository.GetByCategoryAsync(category);
    }

    public async Task<Product> UpdatePriceAsync(Guid productId, decimal newPrice)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            throw new EntityNotFoundException("Product", productId.ToString());
        }

        var validation = _productValidator.ValidatePriceUpdate(product.Price, newPrice);
        validation.ThrowIfInvalid();

        product.Price = newPrice;
        product.UpdatedAt = DateTime.UtcNow;
        await _productRepository.UpdateAsync(product);

        return product;
    }

    public async Task<Product> UpdateStockAsync(Guid productId, int adjustment)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            throw new EntityNotFoundException("Product", productId.ToString());
        }

        var validation = _productValidator.ValidateStockUpdate(product.StockQuantity, adjustment);
        validation.ThrowIfInvalid();

        product.StockQuantity += adjustment;
        product.UpdatedAt = DateTime.UtcNow;
        await _productRepository.UpdateAsync(product);

        return product;
    }

    public async Task<Product> ActivateProductAsync(Guid productId)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            throw new EntityNotFoundException("Product", productId.ToString());
        }

        if (product.IsActive)
        {
            throw new DomainException("Product is already active.", "ALREADY_ACTIVE");
        }

        product.IsActive = true;
        product.UpdatedAt = DateTime.UtcNow;
        await _productRepository.UpdateAsync(product);

        return product;
    }

    public async Task<Product> DeactivateProductAsync(Guid productId)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            throw new EntityNotFoundException("Product", productId.ToString());
        }

        if (!product.IsActive)
        {
            throw new DomainException("Product is already deactivated.", "ALREADY_DEACTIVATED");
        }

        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;
        await _productRepository.UpdateAsync(product);

        return product;
    }

    public async Task<IEnumerable<Product>> GetLowStockProductsAsync(int threshold = 10)
    {
        var allProducts = await _productRepository.GetActiveProductsAsync();
        return allProducts.Where(p => p.StockQuantity <= threshold);
    }
}
