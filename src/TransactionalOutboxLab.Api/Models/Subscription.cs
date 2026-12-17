namespace TransactionalOutboxLab.Api.Models;

public class Subscription
{
    public Guid Id { get; set; }

    public Guid AuthorId { get; set; }

    public User Author { get; set; } = null!;

    public decimal Price { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}