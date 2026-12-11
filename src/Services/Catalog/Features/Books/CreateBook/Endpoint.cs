using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Catalog.Features.Books.CreateBook;

internal sealed class Endpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/v1/books", CreateAsync).WithName("CreateBook");
    }

    private static async Task<Results<Created<CreatedBook>, ValidationProblem>> CreateAsync(
        Command command,
        IValidator<Command> validator,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return TypedResults.ValidationProblem(validation.ToDictionary());
        }

        var book = await sender.Send(command, cancellationToken);
        return TypedResults.Created($"/api/v1/books/{book.Id}", book);
    }
}
