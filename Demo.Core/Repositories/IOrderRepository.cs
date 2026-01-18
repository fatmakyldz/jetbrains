using Demo.Core.Models;

namespace Demo.Core.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id);
    Task<IEnumerable<Order>> GetByCustomerIdAsync(Guid customerId);
    Task<IEnumerable<Order>> GetByStatusAsync(OrderStatus status);
    Task<IEnumerable<Order>> GetOrdersInDateRangeAsync(DateTime from, DateTime to);
    Task AddAsync(Order order);
    Task UpdateAsync(Order order);
    Task UpdateStatusAsync(Guid id, OrderStatus status);
}
