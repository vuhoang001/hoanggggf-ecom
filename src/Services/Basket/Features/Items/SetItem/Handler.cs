using Basket.Domain.AggregatesModel.Baskets;
using Basket.Infrastructure;
using Mediator;

namespace Basket.Features.Items.SetItem;

internal sealed class Handler(CatalogPriceClient catalog, RedisBasketStore baskets) : ICommandHandler<Command, SetItemResult>
{
    public async ValueTask<SetItemResult> Handle(Command command, CancellationToken cancellationToken)
    {
        var quote = await catalog.GetPriceAsync(command.BookId, cancellationToken);
        var item = new BasketItem(command.BookId, command.Quantity, quote.PriceMinorUnits, quote.Revision);
        var revision = await baskets.SetItemAsync(command.UserId, item, cancellationToken);
        return new SetItemResult(revision, quote.PriceMinorUnits);
    }
}
