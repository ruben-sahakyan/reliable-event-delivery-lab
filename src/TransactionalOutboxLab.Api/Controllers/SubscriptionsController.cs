using Microsoft.AspNetCore.Mvc;
using TransactionalOutboxLab.Api.Data;
using TransactionalOutboxLab.Api.DTOs.Subscriptions;
using Microsoft.EntityFrameworkCore;
using TransactionalOutboxLab.Api.Models;
using TransactionalOutboxLab.Api.Events;
using System.Text.Json;

namespace TransactionalOutboxLab.Api.Controllers;

[ApiController]
[Route("api/subscriptions")]
public class SubscriptionsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public SubscriptionsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpPost("{subscriptionId}/purchase")]
    [ProducesResponseType(typeof(PurchaseSubscriptionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PurchaseSubscriptionResponse>> Purchase(
        Guid subscriptionId,
        [FromBody] PurchaseSubscriptionRequest request)
    {
        if (subscriptionId == Guid.Empty)
        {
            return BadRequest("Subscription ID is required.");
        }

        if (request.BuyerId == Guid.Empty)
        {
            return BadRequest("Buyer ID is required.");
        }

        var subscription = await _dbContext.Subscriptions
            .Include(s => s.Author)
            .FirstOrDefaultAsync(s => s.Id == subscriptionId);

        if (subscription is null)
        {
            return NotFound("Subscription not found.");
        }

        if (subscription.AuthorId == request.BuyerId)
        {
            return Conflict("Cannot purchase your own subscription.");
        }

        var buyer = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == request.BuyerId);

        if (buyer is null)
        {
            return NotFound("Buyer not found.");
        }

        var buyerWallet = await _dbContext.Wallets
            .FirstOrDefaultAsync(w => w.UserId == buyer.Id);

        if (buyerWallet is null)
        {
            return NotFound("Buyer wallet not found.");
        }

        var sellerWallet = await _dbContext.Wallets
            .FirstOrDefaultAsync(w => w.UserId == subscription.AuthorId);

        if (sellerWallet is null)
        {
            return NotFound("Seller wallet not found.");
        }

        if (buyerWallet.Balance < subscription.Price)
        {
            return Conflict("Insufficient funds.");
        }

        var now = DateTime.UtcNow;

        // 1. Create transaction record
        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            SubscriptionId = subscription.Id,
            BuyerId = buyer.Id,
            SellerId = subscription.AuthorId,
            Amount = subscription.Price,
            CreatedAt = now
        };

        _dbContext.Transactions.Add(transaction);

        buyerWallet.Balance -= subscription.Price;
        buyerWallet.UpdatedAt = now;

        sellerWallet.Balance += subscription.Price;
        sellerWallet.UpdatedAt = now;


        var subscriptionPurchasedEvent = new SubscriptionPurchasedEvent
        {
            EventId = Guid.NewGuid(),
            OccurredAt = transaction.CreatedAt,

            Data = new SubscriptionPurchasedEventData
            {
                TransactionId = transaction.Id,
                SubscriptionId = subscription.Id,

                BuyerId = buyer.Id,
                BuyerFirstName = buyer.FirstName,
                BuyerLastName = buyer.LastName,
                BuyerEmail = buyer.Email,

                SellerId = subscription.AuthorId,
                SellerFirstName = subscription.Author.FirstName,

                Amount = transaction.Amount
            }
        };

        var outboxMessage = new OutboxMessage
        {
            Id = subscriptionPurchasedEvent.EventId,
            Type = subscriptionPurchasedEvent.EventType,
            Payload = JsonSerializer.Serialize(
                subscriptionPurchasedEvent,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            Status = false,
            AttemptCount = 0,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.OutboxMessages.Add(outboxMessage);

        await _dbContext.SaveChangesAsync();

        if (Environment.GetEnvironmentVariable("SIMULATE_CRASH_AFTER_DB_COMMIT") == "true")
        {
            Environment.FailFast(
                $"Simulated Producer crash after database commit. " +
                $"TransactionId: {transaction.Id}, " +
                $"EventId: {subscriptionPurchasedEvent.EventId}");
        }

        // 4. Return response
        var response = new PurchaseSubscriptionResponse
        {
            TransactionId = transaction.Id,
            SubscriptionId = transaction.SubscriptionId,
            BuyerId = transaction.BuyerId,
            SellerId = transaction.SellerId,
            Amount = transaction.Amount
        };

        return StatusCode(StatusCodes.Status201Created, response);
    }
}