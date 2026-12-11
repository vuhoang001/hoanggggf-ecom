namespace Basket.Domain.AggregatesModel.Baskets;

public sealed record BasketItem(Guid BookId, int Quantity, long PriceMinorUnits, long CatalogRevision);
