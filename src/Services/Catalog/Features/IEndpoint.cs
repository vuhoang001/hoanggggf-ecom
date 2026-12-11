namespace Catalog.Features;

internal interface IEndpoint
{
    void Map(IEndpointRouteBuilder endpoints);
}
