using Basket.Features;
using Basket.Infrastructure;
using Basket.IntegrationEvents.EventHandling;
using Contracts.Catalog.V1;
using Contracts.IntegrationEvents.Events;
using Wolverine;
using Wolverine.RabbitMQ;

namespace Basket;

public sealed class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.AddRedisClient("redis");
        builder.Services.AddSingleton<RedisBasketStore>();
        builder.Services.AddSingleton<RedisBookPrices>();
        builder.Services.AddGrpcClient<BookPriceService.BookPriceServiceClient>((services, options) =>
        {
            var address = services.GetRequiredService<IConfiguration>()["CatalogGrpc:Address"]
                ?? throw new InvalidOperationException("The Catalog gRPC address is missing.");
            options.Address = new Uri(address);
        }).AddStandardResilienceHandler();
        builder.Services.AddMediator(options => options.ServiceLifetime = ServiceLifetime.Scoped);
        builder.Services.AddProblemDetails();
        builder.Services.AddSingleton<IEndpoint, Features.Items.SetItem.Endpoint>();
        builder.Services.AddSingleton<IEndpoint, Features.Baskets.GetBasket.Endpoint>();
        builder.Host.UseWolverine(options =>
        {
            options.Discovery.DisableConventionalDiscovery();
            options.Discovery.IncludeType<BookUpdatedHandler>();
            options.CodeGeneration.AlwaysUseServiceLocationFor<RedisBookPrices>();
            options.UseRabbitMqUsingNamedConnection("rabbitmq")
                .DeclareExchange(BookUpdated.Exchange, exchange => exchange.BindQueue(BookUpdated.BasketQueue, ""))
                .AutoProvision();
            options.ListenToRabbitQueue(BookUpdated.BasketQueue).ProcessInline();
        });

        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        if (app.Environment.IsDevelopment())
        {
            foreach (var endpoint in app.Services.GetServices<IEndpoint>())
            {
                endpoint.Map(app);
            }
        }

        await app.RunAsync();
    }
}
