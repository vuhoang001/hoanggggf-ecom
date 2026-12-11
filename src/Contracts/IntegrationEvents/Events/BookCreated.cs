namespace Contracts.IntegrationEvents.Events;

public sealed record BookCreated(Guid BookId, long PriceMinorUnits, long Revision)
{
    public const string Exchange = "catalog.book-created.v1";
}
