using System.Collections.Concurrent;
using FridgeRecipe.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace FridgeRecipe.Infrastructure.Caching;

public sealed class MemoryCacheService(IMemoryCache cache) : ICacheService
{
    private static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(10);
    private readonly ConcurrentDictionary<string, DateTimeOffset> _keys = new(StringComparer.Ordinal);

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (cache.TryGetValue(key, out T? value))
        {
            return Task.FromResult(value);
        }

        _keys.TryRemove(key, out _);
        return Task.FromResult(default(T));
    }

    public Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? lifetime = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var expiration = lifetime ?? DefaultLifetime;
        cache.Set(key, value, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration
        });
        _keys[key] = DateTimeOffset.UtcNow.Add(expiration);
        RemoveExpiredKeys();
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        cache.Remove(key);
        _keys.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public Task RemoveByPrefixAsync(string keyPrefix, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        foreach (var key in _keys.Keys.Where(key => key.StartsWith(keyPrefix, StringComparison.Ordinal)))
        {
            cache.Remove(key);
            _keys.TryRemove(key, out _);
        }

        return Task.CompletedTask;
    }

    private void RemoveExpiredKeys()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var item in _keys.Where(item => item.Value <= now))
        {
            cache.Remove(item.Key);
            _keys.TryRemove(item.Key, out _);
        }
    }
}
