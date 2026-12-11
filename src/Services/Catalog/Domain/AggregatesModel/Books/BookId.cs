using Vogen;

namespace Catalog.Domain.AggregatesModel.Books;

[ValueObject<Guid>]
public readonly partial struct BookId
{
    public static BookId New() => From(Guid.CreateVersion7());
}
