namespace Contracts.IntegrationEvents.Events;

public sealed record BookUpdated(Guid BookId, long PriceMinorUnits, long Revision)
{
    public const string Exchange = "catalog.book-updated.v1";
    public const string BasketQueue = "basket.book-updated.v1";
}
