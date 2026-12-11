using Catalog.Domain.AggregatesModel.Books;
using Catalog.Infrastructure;
using Contracts.IntegrationEvents.Events;
using Mediator;
using Wolverine.EntityFrameworkCore;

namespace Catalog.Features.Books.UpdateBook;

public sealed class Handler(IDbContextOutbox<CatalogDbContext> outbox) : ICommandHandler<Command, bool>
{
    public async ValueTask<bool> Handle(Command command, CancellationToken cancellationToken)
    {
        var book = await outbox.DbContext.Books.FindAsync([BookId.From(command.BookId)], cancellationToken);
        if (book is null)
        {
            return false;
        }

        book.Update(command.Title!, command.Price);
        await outbox.PublishAsync(new BookUpdated(book.Id.Value, (long)(book.Price * 100), book.Revision));
        await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
        return true;
    }
}
