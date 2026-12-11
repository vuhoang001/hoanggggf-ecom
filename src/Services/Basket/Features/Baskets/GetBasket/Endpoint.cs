using Basket.Infrastructure;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Basket.Features.Baskets.GetBasket;

internal sealed class Endpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/api/v1/baskets/{userId:guid}", GetAsync).WithName("GetBasket");

    private static async Task<Results<Ok<BasketResponse>, NotFound>> GetAsync(
        Guid userId, RedisBasketStore baskets, RedisBookPrices prices, CancellationToken cancellationToken)
    {
        var basket = await baskets.GetAsync(userId, cancellationToken);
        if (basket is null)
        {
            return TypedResults.NotFound();
        }

        var items = await Task.WhenAll(basket.Items.Select(async item =>
            new ItemResponse(item.BookId, item.Quantity, item.PriceMinorUnits,
                await prices.GetAsync(item.BookId, cancellationToken, item.CatalogRevision))));
        return TypedResults.Ok(new BasketResponse(basket.Revision, items));
    }

    internal sealed record BasketResponse(long Revision, ItemResponse[] Items);
    internal sealed record ItemResponse(Guid BookId, int Quantity, long PriceMinorUnits, long? LatestEventPriceMinorUnits);
}
