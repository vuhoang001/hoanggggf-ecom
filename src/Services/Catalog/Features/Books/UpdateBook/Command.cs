using Mediator;

namespace Catalog.Features.Books.UpdateBook;

public sealed record Command(Guid BookId, string? Title, decimal Price) : ICommand<bool>;
