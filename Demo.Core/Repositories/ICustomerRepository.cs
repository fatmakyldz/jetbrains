using Demo.Core.Models;

namespace Demo.Core.Repositories;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(Guid id);
    Task<Customer?> GetByEmailAsync(string email);
    Task<IEnumerable<Customer>> GetByTierAsync(CustomerTier tier);
    Task<IEnumerable<Customer>> GetActiveCustomersAsync();
    Task<bool> ExistsAsync(Guid id);
    Task<bool> EmailExistsAsync(string email);
    Task AddAsync(Customer customer);
    Task UpdateAsync(Customer customer);
    Task UpdateTierAsync(Guid id, CustomerTier tier);
    Task IncrementOrderStatsAsync(Guid id, decimal orderAmount);
}
