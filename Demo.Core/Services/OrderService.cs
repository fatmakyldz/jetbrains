using Demo.Core.DTOs;
using Demo.Core.Exceptions;
using Demo.Core.Models;
using Demo.Core.Repositories;
using Demo.Core.Validators;

namespace Demo.Core.Services;

public interface IOrderService
{
    Task<Order> CreateOrderAsync(CreateOrderRequest request);
    Task<Order> GetOrderByIdAsync(Guid orderId);
    Task<IEnumerable<Order>> GetCustomerOrdersAsync(Guid customerId);
    Task<Order> ConfirmOrderAsync(Guid orderId);
    Task<Order> ShipOrderAsync(Guid orderId);
    Task<Order> DeliverOrderAsync(Guid orderId);
    Task<Order> CancelOrderAsync(Guid orderId);
    Task<Order> RefundOrderAsync(Guid orderId);
    Task<OrderSummary> GetOrderSummaryAsync(DateTime from, DateTime to);
}

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly ICouponRepository _couponRepository;
    private readonly IOrderValidator _orderValidator;
    private readonly ICouponValidator _couponValidator;
    private readonly IPricingService _pricingService;

    public OrderService(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        ICustomerRepository customerRepository,
        ICouponRepository couponRepository,
        IOrderValidator orderValidator,
        ICouponValidator couponValidator,
        IPricingService pricingService)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _customerRepository = customerRepository;
        _couponRepository = couponRepository;
        _orderValidator = orderValidator;
        _couponValidator = couponValidator;
        _pricingService = pricingService;
    }

    public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
    {
        // Validate request
        var validation = _orderValidator.ValidateCreateOrderRequest(request);
        validation.ThrowIfInvalid();

        // Verify customer exists and is active
        var customer = await _customerRepository.GetByIdAsync(request.CustomerId);
        if (customer == null)
        {
            throw new EntityNotFoundException("Customer", request.CustomerId.ToString());
        }
        if (!customer.IsActive)
        {
            throw new CustomerNotActiveException(request.CustomerId);
        }

        // Build order items and verify stock
        var orderItems = new List<OrderItem>();
        foreach (var itemRequest in request.Items)
        {
            var product = await _productRepository.GetByIdAsync(itemRequest.ProductId);
            if (product == null)
            {
                throw new EntityNotFoundException("Product", itemRequest.ProductId.ToString());
            }
            if (!product.IsActive)
            {
                throw new DomainException($"Product '{product.Name}' is not available.");
            }
            if (product.StockQuantity < itemRequest.Quantity)
            {
                throw new InsufficientStockException(product.Id, itemRequest.Quantity, product.StockQuantity);
            }

            orderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = itemRequest.Quantity,
                UnitPrice = product.Price,
                TotalPrice = product.Price * itemRequest.Quantity
            });
        }

        // Calculate pricing
        var subTotal = orderItems.Sum(x => x.TotalPrice);
        var shippingCost = _pricingService.CalculateShipping(subTotal, request.ShippingAddress.Country);
        var taxAmount = _pricingService.CalculateTax(subTotal, request.ShippingAddress.Country);

        // Apply coupon if provided
        decimal discountAmount = 0;
        Coupon? coupon = null;
        if (!string.IsNullOrEmpty(request.CouponCode))
        {
            coupon = await _couponRepository.GetByCodeAsync(request.CouponCode);
            if (coupon == null)
            {
                throw new CouponNotValidException(request.CouponCode, "Coupon not found.");
            }

            var couponValidation = _couponValidator.ValidateCouponUsage(coupon, subTotal, DateTime.UtcNow);
            if (!couponValidation.IsValid)
            {
                throw new CouponNotValidException(request.CouponCode, couponValidation.Errors.First());
            }

            discountAmount = coupon.CalculateDiscount(subTotal);

            if (coupon.Type == CouponType.FreeShipping)
            {
                shippingCost = 0;
            }
        }

        // Apply customer tier discount
        var customerDiscount = subTotal * (customer.GetDiscountPercentage() / 100);
        discountAmount += customerDiscount;

        // Create order
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            Items = orderItems,
            Status = OrderStatus.Pending,
            SubTotal = subTotal,
            TaxAmount = taxAmount,
            ShippingCost = shippingCost,
            DiscountAmount = discountAmount,
            TotalAmount = subTotal + taxAmount + shippingCost - discountAmount,
            CouponCode = request.CouponCode,
            ShippingAddress = new ShippingAddress
            {
                FullName = request.ShippingAddress.FullName,
                Street = request.ShippingAddress.Street,
                City = request.ShippingAddress.City,
                PostalCode = request.ShippingAddress.PostalCode,
                Country = request.ShippingAddress.Country,
                Phone = request.ShippingAddress.Phone
            },
            CreatedAt = DateTime.UtcNow
        };

        // Reserve stock
        foreach (var item in orderItems)
        {
            await _productRepository.UpdateStockAsync(item.ProductId, -item.Quantity);
        }

        // Increment coupon usage
        if (coupon != null)
        {
            await _couponRepository.IncrementUsageAsync(coupon.Code);
        }

        await _orderRepository.AddAsync(order);

        return order;
    }

    public async Task<Order> GetOrderByIdAsync(Guid orderId)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new EntityNotFoundException("Order", orderId.ToString());
        }
        return order;
    }

    public async Task<IEnumerable<Order>> GetCustomerOrdersAsync(Guid customerId)
    {
        var customer = await _customerRepository.GetByIdAsync(customerId);
        if (customer == null)
        {
            throw new EntityNotFoundException("Customer", customerId.ToString());
        }

        return await _orderRepository.GetByCustomerIdAsync(customerId);
    }

    public async Task<Order> ConfirmOrderAsync(Guid orderId)
    {
        return await TransitionOrderStatusAsync(orderId, OrderStatus.Confirmed);
    }

    public async Task<Order> ShipOrderAsync(Guid orderId)
    {
        var order = await TransitionOrderStatusAsync(orderId, OrderStatus.Shipped);

        // Additional logic for shipping could go here
        // e.g., generate tracking number, notify customer

        return order;
    }

    public async Task<Order> DeliverOrderAsync(Guid orderId)
    {
        var order = await TransitionOrderStatusAsync(orderId, OrderStatus.Delivered);

        order.CompletedAt = DateTime.UtcNow;
        await _orderRepository.UpdateAsync(order);

        // Update customer stats
        await _customerRepository.IncrementOrderStatsAsync(order.CustomerId, order.TotalAmount);

        return order;
    }

    public async Task<Order> CancelOrderAsync(Guid orderId)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new EntityNotFoundException("Order", orderId.ToString());
        }

        var cancellationValidation = _orderValidator.ValidateOrderForCancellation(order);
        cancellationValidation.ThrowIfInvalid();

        // Restore stock
        foreach (var item in order.Items)
        {
            await _productRepository.UpdateStockAsync(item.ProductId, item.Quantity);
        }

        order.Status = OrderStatus.Cancelled;
        await _orderRepository.UpdateAsync(order);

        return order;
    }

    public async Task<Order> RefundOrderAsync(Guid orderId)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new EntityNotFoundException("Order", orderId.ToString());
        }

        if (order.Status != OrderStatus.Delivered)
        {
            throw new InvalidOrderStateException(order.Status.ToString(), "refund");
        }

        // Restore stock for refunded items
        foreach (var item in order.Items)
        {
            await _productRepository.UpdateStockAsync(item.ProductId, item.Quantity);
        }

        order.Status = OrderStatus.Refunded;
        await _orderRepository.UpdateAsync(order);

        return order;
    }

    public async Task<OrderSummary> GetOrderSummaryAsync(DateTime from, DateTime to)
    {
        var orders = await _orderRepository.GetOrdersInDateRangeAsync(from, to);
        var orderList = orders.ToList();

        var completedOrders = orderList.Where(o =>
            o.Status == OrderStatus.Delivered || o.Status == OrderStatus.Shipped).ToList();

        return new OrderSummary
        {
            TotalOrders = orderList.Count,
            TotalRevenue = completedOrders.Sum(o => o.TotalAmount),
            AverageOrderValue = completedOrders.Any()
                ? completedOrders.Average(o => o.TotalAmount)
                : 0,
            OrdersByStatus = orderList
                .GroupBy(o => o.Status)
                .ToDictionary(g => g.Key, g => g.Count())
        };
    }

    private async Task<Order> TransitionOrderStatusAsync(Guid orderId, OrderStatus newStatus)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new EntityNotFoundException("Order", orderId.ToString());
        }

        var validation = _orderValidator.ValidateOrderStateTransition(order.Status, newStatus);
        validation.ThrowIfInvalid();

        order.Status = newStatus;
        await _orderRepository.UpdateAsync(order);

        return order;
    }
}
