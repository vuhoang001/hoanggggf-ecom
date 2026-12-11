using Catalog.Domain.AggregatesModel.Books;
using Microsoft.EntityFrameworkCore;
using Wolverine.EntityFrameworkCore;

namespace Catalog.Infrastructure;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<Book> Books => Set<Book>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.MapWolverineEnvelopeStorage("wolverine");
        var books = modelBuilder.Entity<Book>();
        books.ToTable("books");
        books.HasKey(book => book.Id).HasName("pk_books");
        books.Property(book => book.Id)
            .HasColumnName("id")
            .HasConversion(id => id.Value, value => BookId.From(value))
            .ValueGeneratedNever();
        books.Property(book => book.Title)
            .HasColumnName("title")
            .HasMaxLength(Book.TitleMaxLength)
            .IsRequired();
        books.Property(book => book.Revision).HasColumnName("revision").IsConcurrencyToken();
        books.Property(book => book.Price)
            .HasColumnName("price")
            .HasPrecision(Book.PricePrecision, Book.PriceScale);
    }
}
