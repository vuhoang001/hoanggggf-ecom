using Contracts.Catalog.V1;
using Grpc.Core;

namespace Basket.Infrastructure;

internal sealed class CatalogPriceClient(BookPriceService.BookPriceServiceClient client, IConfiguration configuration)
{
    public async Task<GetBookPriceResponse> GetPriceAsync(Guid bookId, CancellationToken cancellationToken)
    {
        var key = configuration["CatalogGrpc:Key"]
            ?? throw new InvalidOperationException("The Catalog service credential is missing.");
        var headers = new Metadata { { "x-service-key", key } };
        return await client.GetBookPriceAsync(
            new GetBookPriceRequest { BookId = bookId.ToString("D") },
            headers,
            deadline: DateTime.UtcNow.AddSeconds(3),
            cancellationToken: cancellationToken).ResponseAsync;
    }
}
