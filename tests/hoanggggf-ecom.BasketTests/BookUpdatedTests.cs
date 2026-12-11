using Basket.Infrastructure;
using Basket.IntegrationEvents.EventHandling;
using Contracts.IntegrationEvents.Events;
using Shouldly;
using StackExchange.Redis;
using Testcontainers.Redis;
using TUnit.Core;

namespace Basket.Tests;

public sealed class BookUpdatedTests
{
    [Test]
    public async Task Duplicate_older_delivery_does_not_overwrite_a_newer_price(CancellationToken cancellationToken)
    {
        await using var redis = new RedisBuilder("redis:7-alpine").Build();
        await redis.StartAsync(cancellationToken);
        await using var connection = await ConnectionMultiplexer.ConnectAsync(redis.GetConnectionString())
            .WaitAsync(cancellationToken);
        var prices = new RedisBookPrices(connection);
        var handler = new BookUpdatedHandler(prices);
        var bookId = Guid.CreateVersion7();
        var deliveredTwice = new BookUpdated(bookId, 1_200, 2);

        await handler.HandleAsync(deliveredTwice, cancellationToken);
        (await prices.GetAsync(bookId, cancellationToken)).ShouldBe(1_200L);

        await handler.HandleAsync(new BookUpdated(bookId, 1_500, 3), cancellationToken);
        await handler.HandleAsync(deliveredTwice, cancellationToken);

        (await prices.GetAsync(bookId, cancellationToken)).ShouldBe(1_500L);
    }

    [Test]
    public async Task Redis_rejects_a_repeated_revision(CancellationToken cancellationToken)
    {
        await using var redis = new RedisBuilder("redis:7-alpine").Build();
        await redis.StartAsync(cancellationToken);
        await using var connection = await ConnectionMultiplexer.ConnectAsync(redis.GetConnectionString())
            .WaitAsync(cancellationToken);
        var prices = new RedisBookPrices(connection);
        var message = new BookUpdated(Guid.CreateVersion7(), 1_200, 2);

        (await prices.ApplyAsync(message, cancellationToken)).ShouldBeTrue();
        (await prices.ApplyAsync(message, cancellationToken)).ShouldBeFalse();
    }
}
