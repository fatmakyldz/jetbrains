using Demo.Core.Exceptions;
using Demo.Core.Models;
using Demo.Core.Repositories;
using Demo.Core.Validators;

namespace Demo.Core.Services;

public interface ICustomerService
{
    Task<Customer> RegisterCustomerAsync(string email, string firstName, string lastName, string? phone = null);
    Task<Customer> GetCustomerByIdAsync(Guid customerId);
    Task<Customer> GetCustomerByEmailAsync(string email);
    Task<Customer> UpdateCustomerAsync(Guid customerId, string firstName, string lastName, string? phone);
    Task<Customer> DeactivateCustomerAsync(Guid customerId);
    Task<Customer> ReactivateCustomerAsync(Guid customerId);
    Task<CustomerTier> CalculateAndUpdateTierAsync(Guid customerId);
    Task<IEnumerable<Customer>> GetCustomersByTierAsync(CustomerTier tier);
}

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;
    private readonly ICustomerValidator _customerValidator;

    public CustomerService(ICustomerRepository customerRepository, ICustomerValidator customerValidator)
    {
        _customerRepository = customerRepository;
        _customerValidator = customerValidator;
    }

    public async Task<Customer> RegisterCustomerAsync(string email, string firstName, string lastName, string? phone = null)
    {
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            Email = email.Trim().ToLowerInvariant(),
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            Phone = phone?.Trim(),
            Tier = CustomerTier.Bronze,
            TotalSpent = 0,
            OrderCount = 0,
            IsActive = true,
            RegisteredAt = DateTime.UtcNow
        };

        var validation = _customerValidator.ValidateCustomer(customer);
        validation.ThrowIfInvalid();

        var existingCustomer = await _customerRepository.GetByEmailAsync(customer.Email);
        if (existingCustomer != null)
        {
            throw new DomainException($"A customer with email '{email}' already exists.", "DUPLICATE_EMAIL");
        }

        await _customerRepository.AddAsync(customer);

        return customer;
    }

    public async Task<Customer> GetCustomerByIdAsync(Guid customerId)
    {
        var customer = await _customerRepository.GetByIdAsync(customerId);
        if (customer == null)
        {
            throw new EntityNotFoundException("Customer", customerId.ToString());
        }
        return customer;
    }

    public async Task<Customer> GetCustomerByEmailAsync(string email)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        var emailValidation = _customerValidator.ValidateEmail(normalizedEmail);
        emailValidation.ThrowIfInvalid();

        var customer = await _customerRepository.GetByEmailAsync(normalizedEmail);
        if (customer == null)
        {
            throw new EntityNotFoundException("Customer", email);
        }
        return customer;
    }

    public async Task<Customer> UpdateCustomerAsync(Guid customerId, string firstName, string lastName, string? phone)
    {
        var customer = await _customerRepository.GetByIdAsync(customerId);
        if (customer == null)
        {
            throw new EntityNotFoundException("Customer", customerId.ToString());
        }

        customer.FirstName = firstName.Trim();
        customer.LastName = lastName.Trim();
        customer.Phone = phone?.Trim();

        var validation = _customerValidator.ValidateCustomer(customer);
        validation.ThrowIfInvalid();

        await _customerRepository.UpdateAsync(customer);

        return customer;
    }

    public async Task<Customer> DeactivateCustomerAsync(Guid customerId)
    {
        var customer = await _customerRepository.GetByIdAsync(customerId);
        if (customer == null)
        {
            throw new EntityNotFoundException("Customer", customerId.ToString());
        }

        if (!customer.IsActive)
        {
            throw new DomainException("Customer is already deactivated.", "ALREADY_DEACTIVATED");
        }

        customer.IsActive = false;
        await _customerRepository.UpdateAsync(customer);

        return customer;
    }

    public async Task<Customer> ReactivateCustomerAsync(Guid customerId)
    {
        var customer = await _customerRepository.GetByIdAsync(customerId);
        if (customer == null)
        {
            throw new EntityNotFoundException("Customer", customerId.ToString());
        }

        if (customer.IsActive)
        {
            throw new DomainException("Customer is already active.", "ALREADY_ACTIVE");
        }

        customer.IsActive = true;
        await _customerRepository.UpdateAsync(customer);

        return customer;
    }

    public async Task<CustomerTier> CalculateAndUpdateTierAsync(Guid customerId)
    {
        var customer = await _customerRepository.GetByIdAsync(customerId);
        if (customer == null)
        {
            throw new EntityNotFoundException("Customer", customerId.ToString());
        }

        var newTier = CustomerValidator.DetermineTierBySpent(customer.TotalSpent);

        if (newTier != customer.Tier)
        {
            await _customerRepository.UpdateTierAsync(customerId, newTier);
            customer.Tier = newTier;
        }

        return newTier;
    }

    public async Task<IEnumerable<Customer>> GetCustomersByTierAsync(CustomerTier tier)
    {
        return await _customerRepository.GetByTierAsync(tier);
    }
}
