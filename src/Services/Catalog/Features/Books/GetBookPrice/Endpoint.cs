using System.Security.Cryptography;
using System.Text;
using Catalog.Domain.AggregatesModel.Books;
using Catalog.Infrastructure;
using Contracts.Catalog.V1;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Features.Books.GetBookPrice;

public sealed class Endpoint(CatalogDbContext database, IConfiguration configuration) : BookPriceService.BookPriceServiceBase
{
    public override async Task<GetBookPriceResponse> GetBookPrice(GetBookPriceRequest request, ServerCallContext context)
    {
        var expectedKey = configuration["CatalogGrpc:Key"];
        var suppliedKey = context.RequestHeaders.GetValue("x-service-key");
        if (string.IsNullOrEmpty(expectedKey) || suppliedKey is null ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(suppliedKey), Encoding.UTF8.GetBytes(expectedKey)))
        {
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Service credential required."));
        }

        if (!Guid.TryParse(request.BookId, out var bookId) || bookId == Guid.Empty)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid book ID."));
        }

        var id = BookId.From(bookId);
        var bookPrice = await database.Books.AsNoTracking().Where(book => book.Id == id)
            .Select(book => new { book.Price, book.Revision }).SingleOrDefaultAsync(context.CancellationToken);
        return bookPrice is not null
            ? new GetBookPriceResponse { PriceMinorUnits = (long)(bookPrice.Price * 100), Revision = bookPrice.Revision }
            : throw new RpcException(new Status(StatusCode.NotFound, "Book not found."));
    }
}
