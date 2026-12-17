using Microsoft.EntityFrameworkCore;
using TransactionalOutboxLab.Api.Models;

namespace TransactionalOutboxLab.Api.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext)
    {
        if (await dbContext.Users.AnyAsync())
        {
            Console.WriteLine("Database already contains users. Seeding skipped.");
            return;
        }

        var now = DateTime.UtcNow;

        var alice = new User
        {
            Id = Guid.Parse("10000000-0000-0000-0000-000000000001"),
            FirstName = "Alice",
            LastName = "Morgan",
            Email = "alice@example.com",
            CreatedAt = now,
            UpdatedAt = now
        };

        var bob = new User
        {
            Id = Guid.Parse("10000000-0000-0000-0000-000000000002"),
            FirstName = "Bob",
            LastName = "Wilson",
            Email = "bob@example.com",
            CreatedAt = now,
            UpdatedAt = now
        };

        var aliceWallet = new Wallet
        {
            Id = Guid.Parse("20000000-0000-0000-0000-000000000001"),
            UserId = alice.Id,
            Balance = 1000.00m,
            CreatedAt = now,
            UpdatedAt = now
        };

        var bobWallet = new Wallet
        {
            Id = Guid.Parse("20000000-0000-0000-0000-000000000002"),
            UserId = bob.Id,
            Balance = 0.00m,
            CreatedAt = now,
            UpdatedAt = now
        };

        var subscription = new Subscription
        {
            Id = Guid.Parse("30000000-0000-0000-0000-000000000001"),
            AuthorId = bob.Id,
            Price = 100.00m,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Users.AddRange(alice, bob);
        dbContext.Wallets.AddRange(aliceWallet, bobWallet);
        dbContext.Subscriptions.Add(subscription);

        await dbContext.SaveChangesAsync();

        Console.WriteLine("Database seeding completed successfully.");
    }
}