using Mediator;

namespace Basket.Features.Items.SetItem;

public sealed record Command(Guid UserId, Guid BookId, int Quantity) : ICommand<SetItemResult>;

public sealed record SetItemResult(long Revision, long PriceMinorUnits);
