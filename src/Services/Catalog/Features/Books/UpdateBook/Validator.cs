using FluentValidation;

namespace Catalog.Features.Books.UpdateBook;

internal sealed class Validator : AbstractValidator<Command>
{
    public Validator()
    {
        RuleFor(command => command.BookId).NotEmpty().OverridePropertyName("bookId");
        RuleFor(command => command.Title).ValidateTitle();
        RuleFor(command => command.Price).ValidatePrice();
    }
}
