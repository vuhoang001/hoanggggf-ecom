using System.Globalization;
using Contracts.IntegrationEvents.Events;
using StackExchange.Redis;

namespace Basket.Infrastructure;

public sealed class RedisBookPrices(IConnectionMultiplexer redis)
{
    // Fixed-width decimal strings compare without Lua's floating-point rounding.
    private const string ApplyScript = """
        local current = redis.call('HGET', KEYS[1], 'revision')
        if current and current >= ARGV[1] then
            return 0
        end
        redis.call('HSET', KEYS[1], 'revision', ARGV[1], 'price', ARGV[2])
        return 1
        """;

    public async Task<bool> ApplyAsync(BookUpdated message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = await redis.GetDatabase().ScriptEvaluateAsync(
            ApplyScript, [Key(message.BookId)],
            [message.Revision.ToString("D19", CultureInfo.InvariantCulture), message.PriceMinorUnits])
            .WaitAsync(cancellationToken);
        return (long)result == 1;
    }

    public async Task<long?> GetAsync(Guid bookId, CancellationToken cancellationToken, long afterRevision = 0)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var quote = await redis.GetDatabase().HashGetAsync(Key(bookId), ["revision", "price"])
            .WaitAsync(cancellationToken);
        return quote[0].IsNull || (long)quote[0] <= afterRevision ? null : (long)quote[1];
    }

    private static RedisKey Key(Guid bookId) => $"catalog-price:{bookId:N}";
}
