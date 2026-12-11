using Catalog.Domain.AggregatesModel.Books;
using Catalog.Infrastructure;
using Contracts.IntegrationEvents.Events;
using Mediator;
using Wolverine.EntityFrameworkCore;

namespace Catalog.Features.Books.CreateBook;

public sealed class Handler(IDbContextOutbox<CatalogDbContext> outbox) : ICommandHandler<Command, CreatedBook>
{
    public async ValueTask<CreatedBook> Handle(Command command, CancellationToken cancellationToken)
    {
        var book = Book.Create(command.Title!, command.Price);
        outbox.DbContext.Books.Add(book);
        await outbox.PublishAsync(new BookCreated(book.Id.Value, (long)(book.Price * 100), book.Revision));
        await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
        return new CreatedBook(book.Id.Value, book.Title, book.Price);
    }
}
