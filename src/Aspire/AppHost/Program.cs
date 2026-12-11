using System.Security.Cryptography;
using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);
var database = builder.AddPostgres("postgres").AddDatabase("catalog");
var rabbit = builder.AddRabbitMQ("rabbitmq");
var redis = builder.AddRedis("redis");
var catalogKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

var catalog = builder.AddDotnetProject("catalog-api", "../../Services/Catalog/Catalog.csproj")
    .WithHttpEndpoint(name: "http", env: "CATALOG_HTTP_PORT")
    .WithHttpEndpoint(name: "grpc", env: "CATALOG_GRPC_PORT")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("CatalogGrpc__Key", catalogKey)
    .WithReference(database)
    .WithReference(rabbit)
    .WaitFor(database)
    .WaitFor(rabbit);

builder.AddDotnetProject("basket-api", "../../Services/Basket/Basket.csproj")
    .WithHttpEndpoint(env: "ASPNETCORE_HTTP_PORTS")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("CatalogGrpc__Address", catalog.GetEndpoint("grpc"))
    .WithEnvironment("CatalogGrpc__Key", catalogKey)
    .WithReference(redis)
    .WithReference(rabbit)
    .WaitFor(redis)
    .WaitFor(rabbit)
    .WaitFor(catalog);

builder.Build().Run();
