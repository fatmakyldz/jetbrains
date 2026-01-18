using Demo.Core.Models;

namespace Demo.Core.Repositories;

public interface ICouponRepository
{
    Task<Coupon?> GetByIdAsync(Guid id);
    Task<Coupon?> GetByCodeAsync(string code);
    Task<IEnumerable<Coupon>> GetActiveCouponsAsync();
    Task<bool> CodeExistsAsync(string code);
    Task AddAsync(Coupon coupon);
    Task UpdateAsync(Coupon coupon);
    Task IncrementUsageAsync(string code);
    Task DeactivateAsync(Guid id);
}
