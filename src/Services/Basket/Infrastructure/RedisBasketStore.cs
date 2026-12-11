using System.Text.Json;
using Basket.Domain.AggregatesModel.Baskets;
using StackExchange.Redis;

namespace Basket.Infrastructure;

internal sealed class RedisBasketStore(IConnectionMultiplexer redis)
{
    private const string RevisionField = "revision";
    private const string RevisionSequence = "{baskets}:revision";
    private const int LifetimeSeconds = 30 * 24 * 60 * 60;

    private const string SetItemScript = """
        redis.call('INCR', KEYS[2])
        local revision = redis.call('GET', KEYS[2])
        redis.call('HSET', KEYS[1], 'revision', revision, ARGV[1], ARGV[2])
        redis.call('EXPIRE', KEYS[1], ARGV[3])
        return revision
        """;

    public async Task<long> SetItemAsync(Guid userId, BasketItem item, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = await redis.GetDatabase().ScriptEvaluateAsync(
            SetItemScript, [BasketKey(userId), RevisionSequence],
            [item.BookId.ToString("N"), JsonSerializer.Serialize(item), LifetimeSeconds])
            .WaitAsync(cancellationToken);
        return (long)result;
    }

    public async Task<BasketSnapshot?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var fields = await redis.GetDatabase().HashGetAllAsync(BasketKey(userId)).WaitAsync(cancellationToken);
        if (fields.Length == 0)
        {
            return null;
        }

        var revision = (long)fields.Single(field => field.Name == RevisionField).Value;
        var items = fields.Where(field => field.Name != RevisionField)
            .Select(field => JsonSerializer.Deserialize<BasketItem>(field.Value.ToString())!).ToArray();
        return new BasketSnapshot(revision, items);
    }

    private static RedisKey BasketKey(Guid userId) => $"{{baskets}}:{userId:N}";

    internal sealed record BasketSnapshot(long Revision, BasketItem[] Items);
}
