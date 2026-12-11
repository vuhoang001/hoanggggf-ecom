using Basket.Infrastructure;
using Contracts.IntegrationEvents.Events;

namespace Basket.IntegrationEvents.EventHandling;

public sealed class BookUpdatedHandler(RedisBookPrices prices)
{
    public Task HandleAsync(BookUpdated message, CancellationToken cancellationToken) =>
        prices.ApplyAsync(message, cancellationToken);
}
