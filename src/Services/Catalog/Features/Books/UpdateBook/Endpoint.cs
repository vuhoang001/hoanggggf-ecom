using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Features.Books.UpdateBook;

internal sealed class Endpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("/api/v1/books/{bookId:guid}", UpdateAsync).WithName("UpdateBook");

    private static async Task<Results<NoContent, NotFound, ValidationProblem, ProblemHttpResult>> UpdateAsync(
        Guid bookId,
        UpdateBookRequest request,
        IValidator<Command> validator,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new Command(bookId, request.Title, request.Price);
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return TypedResults.ValidationProblem(validation.ToDictionary());
        }

        try
        {
            if (!await sender.Send(command, cancellationToken))
            {
                return TypedResults.NotFound();
            }

            return TypedResults.NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: "The book changed concurrently.");
        }
    }

    internal sealed record UpdateBookRequest(string? Title, decimal Price);
}
