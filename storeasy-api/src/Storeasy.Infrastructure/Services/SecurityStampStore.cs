using Milvasoft.Caching.Redis.Accessor;
using Milvasoft.DataAccess.EfCore.Utils;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Domain;
using StackExchange.Redis;
using System.Text.Json;
using IMilvaSecurityStampStore = Milvasoft.Middlewares.SecurityStamp.ISecurityStampStore;
using ISecurityStampStore = Storeasy.Application.Interfaces.ISecurityStampStore;

namespace Storeasy.Infrastructure.Services;

/// <summary>
/// Redis-backed revocation stamp store with the database (<c>User.SessionStamp</c>) as the durable
/// source of truth. Reads are served from Redis for a cheap per-request check; on a cache miss (or
/// any Redis failure) it falls back to the database and repopulates the cache, so a Redis outage
/// degrades to one extra database round trip rather than breaking authentication.
/// <para>
/// A rotation writes the new stamp through to Redis and must run after the caller's transaction has
/// committed. The read-through repopulation only adds a missing entry (SET NX), so a reader that loaded
/// the old stamp from the database just before a rotation can never put it back over the new one.
/// </para>
/// <para>
/// While Redis is disconnected the cache is skipped altogether: a command sent to a reconnecting multiplexer waits
/// in its backlog until the timeout, which would hold every authenticated request for seconds.
/// </para>
/// <para>
/// It is also the store of the stamp validation of Milvasoft.Middlewares. The Redis store of the package is not
/// used: its keys and expiry differ, so a revocation during a rolling deployment would not reach the other version.
/// </para>
/// </summary>
/// <para>
/// A rotation also closes the user's live connections opened with the old stamp (<see cref="IRealtimeConnections"/>).
/// </para>
/// <param name="cache"></param>
/// <param name="userRepository"></param>
/// <param name="cacheKeys"></param>
/// <param name="realtimeConnections"></param>
public class SecurityStampStore(IRedisAccessor cache, IStoreasyRepositoryBase<User> userRepository, CacheKeys cacheKeys, IRealtimeConnections realtimeConnections) : ISecurityStampStore, IMilvaSecurityStampStore
{
    private readonly IRealtimeConnections _realtimeConnections = realtimeConnections;
    private static readonly TimeSpan _cacheExpiry = TimeSpan.FromHours(12);

    private readonly IRedisAccessor _cache = cache;
    private readonly IStoreasyRepositoryBase<User> _userRepository = userRepository;

    // The key is CacheKeys.SecurityStamp under this application's prefix. Another service that shares this Redis and
    // these users (e.g. an admin API) builds the key with this application's CacheKeyOptions, so a revocation it
    // performs takes effect here at once.
    private readonly CacheKeys _cacheKeys = cacheKeys;

    /// <inheritdoc/>
    public async Task<string> GetOrCreateAsync(int userId, CancellationToken cancellationToken = default)
    {
        var current = await GetCurrentAsync(userId, cancellationToken);

        if (!string.IsNullOrEmpty(current))
            return current;

        // A user without a stamp yet (created by a seed or before the first login): assign and persist one now. There is
        // no old stamp that could be re-cached, and the caller (a login) may still be inside a transaction that rolls back,
        // so the entry is dropped rather than written through: the next read repopulates it from what the database committed.
        var stamp = await PersistAsync(userId, cancellationToken);

        await TryRemoveCacheAsync(userId);

        return stamp;
    }

    /// <inheritdoc/>
    public async Task<string> RotateAsync(int userId, CancellationToken cancellationToken = default)
    {
        var stamp = await PersistAsync(userId, cancellationToken);

        // Write-through (the caller has committed): the shared entry holds the new stamp at once, and a reader that
        // still saw the old row cannot overwrite it because the read-through only adds a missing entry.
        await TrySetCacheAsync(userId, stamp);

        await _realtimeConnections.DisconnectAsync(userId, stamp);

        return stamp;
    }

    /// <inheritdoc/>
    public async Task RotateManyAsync(IReadOnlyCollection<int> userIds, CancellationToken cancellationToken = default)
    {
        if (userIds == null || userIds.Count == 0)
            return;

        // One new value for all of them: a stamp is only ever compared with its own user's token.
        var stamp = Generate();
        var ids = userIds.Distinct().ToList();

        await _userRepository.ExecuteUpdateAsync(u => ids.Contains(u.Id), new SetPropertyBuilder<User>().SetPropertyValue(u => u.SessionStamp, stamp), cancellationToken);

        foreach (var userId in ids)
        {
            await TrySetCacheAsync(userId, stamp);

            await _realtimeConnections.DisconnectAsync(userId, stamp);
        }
    }

    /// <summary>
    /// Returns the current stamp the request's token is compared with. An id that is not a user id has no stamp, so the token is rejected.
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<string> GetAsync(string userId, CancellationToken cancellationToken = default)
        => int.TryParse(userId, out var id) ? await GetCurrentAsync(id, cancellationToken) : null;

    /// <summary>
    /// Drops the cached stamp, the next read loads it from the database. Fails when the entry could not be dropped.
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task InvalidateAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (int.TryParse(userId, out var id) && !await TryRemoveCacheAsync(id))
            throw new InvalidOperationException("The cached security stamp could not be removed. The old tokens may still be accepted; repeat the operation.");
    }

    /// <summary>
    /// Returns the user's current stamp from Redis, falling back to the database (and repopulating the
    /// cache) on a miss or any Redis error. Never creates a stamp.
    /// </summary>
    private async Task<string> GetCurrentAsync(int userId, CancellationToken cancellationToken)
    {
        var cached = await TryGetCacheAsync(userId);

        if (!string.IsNullOrEmpty(cached))
            return cached;

        var stamp = await _userRepository.GetFirstOrDefaultAsync(u => u.Id == userId, projection: u => u.SessionStamp, cancellationToken: cancellationToken);

        if (!string.IsNullOrEmpty(stamp))
            await TryAddCacheAsync(userId, stamp);

        return stamp;
    }

    /// <summary>
    /// Generates a new stamp and persists it to the user row.
    /// </summary>
    private async Task<string> PersistAsync(int userId, CancellationToken cancellationToken)
    {
        var stamp = Generate();

        await _userRepository.ExecuteUpdateAsync(userId, new SetPropertyBuilder<User>().SetPropertyValue(u => u.SessionStamp, stamp), cancellationToken);

        return stamp;
    }

    private async Task<string> TryGetCacheAsync(int userId)
    {
        if (!_cache.IsConnected())
            return null;

        try
        {
            // Stored via SetAsync (JSON-serialized), so read through the typed getter to get the plain value.
            return await _cache.GetAsync<string>(_cacheKeys.SecurityStamp(userId));
        }
        catch
        {
            return null;
        }
    }

    private async Task TrySetCacheAsync(int userId, string stamp)
    {
        if (!_cache.IsConnected())
            return;

        try
        {
            await _cache.SetAsync(_cacheKeys.SecurityStamp(userId), stamp, _cacheExpiry);
        }
        catch
        {
            // Redis unavailable: the database remains the source of truth; ignore.
        }
    }

    private async Task TryAddCacheAsync(int userId, string stamp)
    {
        if (!_cache.IsConnected())
            return;

        try
        {
            // Same JSON form as SetAsync writes (read back through the typed getter), but only when no entry exists:
            // a rotation that wrote the new stamp in the meantime always wins over this database read.
            await _cache.GetDatabase().StringSetAsync(_cacheKeys.SecurityStamp(userId), JsonSerializer.Serialize(stamp), _cacheExpiry, When.NotExists);
        }
        catch
        {
            // Redis unavailable: the database remains the source of truth; ignore.
        }
    }

    // False when Redis is unavailable. The database remains the source of truth, so a login ignores it.
    private async Task<bool> TryRemoveCacheAsync(int userId)
    {
        if (!_cache.IsConnected())
            return false;

        try
        {
            await _cache.RemoveAsync(_cacheKeys.SecurityStamp(userId));

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string Generate() => Guid.NewGuid().ToString("N");
}
