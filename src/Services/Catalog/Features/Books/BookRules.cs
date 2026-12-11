using Catalog.Domain.AggregatesModel.Books;
using FluentValidation;

namespace Catalog.Features.Books;

internal static class BookRules
{
    internal static void ValidateTitle<T>(this IRuleBuilder<T, string?> rule) =>
        rule.NotEmpty()
            .Must(title => title is null || title.Trim().Length <= Book.TitleMaxLength)
            .WithMessage($"Book titles must be at most {Book.TitleMaxLength} characters.")
            .OverridePropertyName("title");

    internal static void ValidatePrice<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThan(0)
            .PrecisionScale(Book.PricePrecision, Book.PriceScale, ignoreTrailingZeros: true)
            .OverridePropertyName("price");
}
