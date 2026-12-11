using Mediator;

namespace Catalog.Features.Books.CreateBook;

public sealed record Command(string? Title, decimal Price) : ICommand<CreatedBook>;

public sealed record CreatedBook(Guid Id, string Title, decimal Price);
