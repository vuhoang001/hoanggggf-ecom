using FluentValidation;

namespace Catalog.Features.Books.CreateBook;

internal sealed class Validator : AbstractValidator<Command>
{
    public Validator()
    {
        RuleFor(command => command.Title).ValidateTitle();
        RuleFor(command => command.Price).ValidatePrice();
    }
}
