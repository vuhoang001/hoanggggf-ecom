namespace Catalog.Domain.AggregatesModel.Books;

public sealed class Book
{
    public const int TitleMaxLength = 200;
    public const int PricePrecision = 12;
    public const int PriceScale = 2;
    public const decimal MaximumPrice = 9_999_999_999.99m;

    private Book(BookId id, string title, decimal price)
    {
        Id = id;
        Title = title;
        Price = price;
    }

    public BookId Id { get; private set; }
    public string Title { get; private set; }
    public decimal Price { get; private set; }
    public long Revision { get; private set; } = 1;

    public static Book Create(string title, decimal price)
    {
        return new Book(BookId.New(), NormalizeTitle(title), ValidatePrice(price));
    }

    public void Update(string title, decimal price)
    {
        var nextTitle = NormalizeTitle(title);
        var nextPrice = ValidatePrice(price);
        Revision = checked(Revision + 1);
        Title = nextTitle;
        Price = nextPrice;
    }

    private static string NormalizeTitle(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        title = title.Trim();
        if (title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Book titles must be at most {TitleMaxLength} characters.", nameof(title));
        }

        return title;
    }

    private static decimal ValidatePrice(decimal price)
    {
        if (price <= 0 || price > MaximumPrice || decimal.Round(price, PriceScale) != price)
        {
            throw new ArgumentOutOfRangeException(nameof(price));
        }

        return price;
    }
}
