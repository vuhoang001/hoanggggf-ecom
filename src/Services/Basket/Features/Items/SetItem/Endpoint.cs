using Grpc.Core;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Basket.Features.Items.SetItem;

internal sealed class Endpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("/api/v1/baskets/{userId:guid}/items/{bookId:guid}", SetAsync).WithName("SetBasketItem");

    private static async Task<Results<Ok<SetItemResult>, NotFound, ValidationProblem, ProblemHttpResult>> SetAsync(
        Guid userId, Guid bookId, SetItemRequest request, ISender sender, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty || bookId == Guid.Empty || request.Quantity <= 0)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["item"] = ["A user ID, book ID and positive quantity are required."]
            });
        }

        try
        {
            return TypedResults.Ok(await sender.Send(new Command(userId, bookId, request.Quantity), cancellationToken));
        }
        catch (RpcException exception) when (exception.StatusCode == StatusCode.NotFound)
        {
            return TypedResults.NotFound();
        }
        catch (RpcException exception) when (exception.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Catalog is unavailable.");
        }
    }

    internal sealed record SetItemRequest(int Quantity);
}
