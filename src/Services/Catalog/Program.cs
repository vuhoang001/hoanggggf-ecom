using Catalog.Features;
using Catalog.Infrastructure;
using Contracts.IntegrationEvents.Events;
using FluentValidation;
using JasperFx.Resources;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.Postgresql;
using Wolverine.RabbitMQ;
using CreateBook = Catalog.Features.Books.CreateBook;
using GetBookPrice = Catalog.Features.Books.GetBookPrice;
using UpdateBook = Catalog.Features.Books.UpdateBook;

namespace Catalog;

public sealed class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        if (builder.Configuration.GetValue<int?>("CATALOG_GRPC_PORT") is { } grpcPort)
        {
            var httpPort = builder.Configuration.GetValue<int>("CATALOG_HTTP_PORT");
            builder.WebHost.ConfigureKestrel(options =>
            {
                options.ListenAnyIP(httpPort, endpoint => endpoint.Protocols = HttpProtocols.Http1);
                options.ListenAnyIP(grpcPort, endpoint => endpoint.Protocols = HttpProtocols.Http2);
            });
        }

        builder.Services.AddDbContextPool<CatalogDbContext>((services, options) =>
        {
            var connectionString = services.GetRequiredService<IConfiguration>().GetConnectionString("catalog")
                ?? throw new InvalidOperationException("The Catalog PostgreSQL connection string is missing.");
            options.UseNpgsql(connectionString);
        });
        builder.Host.UseWolverine(options =>
        {
            options.Discovery.DisableConventionalDiscovery();
            options.PersistMessagesWithPostgresqlUsingNamedConnection("catalog", "wolverine");
            options.UseEntityFrameworkCoreTransactions();
            options.UseRabbitMqUsingNamedConnection("rabbitmq").AutoProvision();
            options.PublishMessage<BookCreated>().ToRabbitExchange(BookCreated.Exchange).UseDurableOutbox();
            options.PublishMessage<BookUpdated>()
                .ToRabbitExchange(BookUpdated.Exchange, exchange => exchange.BindQueue(BookUpdated.BasketQueue, ""))
                .UseDurableOutbox();
        });

        builder.Services.AddResourceSetupOnStartup();
        builder.Services.AddGrpc();
        builder.Services.AddProblemDetails();
        builder.Services.AddMediator(options => options.ServiceLifetime = ServiceLifetime.Scoped);
        builder.Services.AddScoped<IValidator<CreateBook.Command>, CreateBook.Validator>();
        builder.Services.AddScoped<IValidator<UpdateBook.Command>, UpdateBook.Validator>();
        builder.Services.AddSingleton<IEndpoint, CreateBook.Endpoint>();
        builder.Services.AddSingleton<IEndpoint, UpdateBook.Endpoint>();

        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.MapGrpcService<GetBookPrice.Endpoint>();

        foreach (var endpoint in app.Services.GetServices<IEndpoint>())
        {
            endpoint.Map(app);
        }

        if (app.Environment.IsDevelopment())
        {
            await using var scope = app.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            await database.Database.ExecuteSqlRawAsync("""
                CREATE TABLE IF NOT EXISTS books (
                    id uuid CONSTRAINT pk_books PRIMARY KEY,
                    title varchar(200) NOT NULL,
                    price numeric(12, 2) NOT NULL,
                    revision bigint NOT NULL
                );
                ALTER TABLE books ADD COLUMN IF NOT EXISTS revision bigint NOT NULL DEFAULT 1;
                """, app.Lifetime.ApplicationStopping);
        }

        await app.RunAsync();
    }
}
