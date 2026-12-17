namespace TransactionalOutboxLab.Api.Models;

public class Wallet
{
    public Guid Id { get; set; }

    public decimal Balance { get; set; }

    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}