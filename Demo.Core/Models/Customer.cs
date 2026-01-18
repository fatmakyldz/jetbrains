namespace Demo.Core.Models;

public class Customer
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public CustomerTier Tier { get; set; }
    public decimal TotalSpent { get; set; }
    public int OrderCount { get; set; }
    public bool IsActive { get; set; }
    public DateTime RegisteredAt { get; set; }
    public DateTime? LastOrderAt { get; set; }

    public string FullName => $"{FirstName} {LastName}";

    public decimal GetDiscountPercentage()
    {
        return Tier switch
        {
            CustomerTier.Bronze => 0m,
            CustomerTier.Silver => 5m,
            CustomerTier.Gold => 10m,
            CustomerTier.Platinum => 15m,
            _ => 0m
        };
    }
}

public enum CustomerTier
{
    Bronze,
    Silver,
    Gold,
    Platinum
}
