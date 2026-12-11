using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Shouldly;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using TUnit.Core;

namespace Catalog.Tests;

public sealed class CreateBookTests
{
    [Test]
    public async Task Post_book_returns_created_with_a_version_7_id(CancellationToken cancellationToken)
    {
        await using var postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
        await using var rabbit = new RabbitMqBuilder("rabbitmq:4-management-alpine").Build();
        await Task.WhenAll(postgres.StartAsync(cancellationToken), rabbit.StartAsync(cancellationToken));
        await using var factory = new CatalogFactory(postgres.GetConnectionString(), rabbit.GetConnectionString());
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/books",
            new { title = "The Left Hand of Darkness", price = 12.50m },
            cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var book = (await response.Content.ReadFromJsonAsync<CreatedBook>(cancellationToken))
            .ShouldNotBeNull();
        book.Id.Version.ShouldBe(7);
        book.Title.ShouldBe("The Left Hand of Darkness");
        book.Price.ShouldBe(12.50m);
        response.Headers.Location?.OriginalString.ShouldBe($"/api/v1/books/{book.Id}");
    }

    private sealed record CreatedBook(Guid Id, string Title, decimal Price);

    private sealed class CatalogFactory(string connectionString, string rabbitConnectionString) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:catalog"] = connectionString,
                    ["ConnectionStrings:rabbitmq"] = rabbitConnectionString
                }));
        }
    }
}
