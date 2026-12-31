using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Milvasoft.DataAccess.EfCore.Bulk;
using Milvasoft.Middlewares.Idempotency;
using Storeasy.Application.Interfaces;
using Storeasy.Domain;
using Storeasy.Infrastructure.Utils;
using Npgsql;
using NpgsqlTypes;
using System.Net.Mime;
using System.Text;

namespace Storeasy.Infrastructure.Services;

/// <summary>
/// Table-backed idempotency keys of the endpoints marked <see cref="MilvaIdempotentAttribute"/>. The claim is a single
/// <c>INSERT ... ON CONFLICT DO NOTHING</c>, so the happy path of a create endpoint costs one extra
/// statement; only a retry pays for the read that follows.
/// </summary>
/// <remarks>
/// A claim whose request never finished (the process died between the claim and the response) is taken over
/// after the reservation duration, otherwise that key would stay blocked until the cleanup job runs. The
/// window is far longer than any of the guarded endpoints takes, so a still-running request is never taken over.
/// Completed keys are deleted by <c>IdempotencyKeyCleanerJob</c>, not by the retention period of the options.
/// </remarks>
/// <param name="dbContextAccessor"></param>
/// <param name="httpContextAccessor"></param>
/// <param name="logger"></param>
public class IdempotencyStore(IStoreasyDbContextAccessor dbContextAccessor, IHttpContextAccessor httpContextAccessor, ILogger<IdempotencyStore> logger) : IIdempotencyStore
{
    private const string _replayContentType = "application/json; charset=utf-8";

    private readonly IMilvaBulkDbContextBase _dbContext = dbContextAccessor.GetDbContext();
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
    private readonly ILogger<IdempotencyStore> _logger = logger;

    private const string _claimSql = """
        INSERT INTO "IdempotencyKeys" ("UserId", "Key", "Endpoint", "RequestHash", "CreationDate")
        VALUES ({0}, {1}, {2}, {3}, now())
        ON CONFLICT ("UserId", "Key") DO NOTHING
        """;

    private const string _takeOverSql = """
        UPDATE "IdempotencyKeys"
           SET "Endpoint" = {2}, "RequestHash" = {3}, "ResponseData" = NULL, "CreationDate" = now()
         WHERE "UserId" = {0}
           AND "Key" = {1}
           AND "CompletedAt" IS NULL
           AND "CreationDate" < now() - {4}::interval
        """;

    private const string _completeSql = """
        UPDATE "IdempotencyKeys"
           SET "ResponseData" = {2}, "CompletedAt" = now()
         WHERE "UserId" = {0}
           AND "Key" = {1}
           AND "CompletedAt" IS NULL
        """;

    private const string _releaseSql = """
        DELETE FROM "IdempotencyKeys"
         WHERE "UserId" = {0}
           AND "Key" = {1}
           AND "CompletedAt" IS NULL
        """;

    /// <inheritdoc/>
    public async Task<IdempotencyReservation> ReserveAsync(string key, string fingerprint, TimeSpan duration, CancellationToken cancellationToken)
    {
        var (userId, clientKey) = IdempotentRequest.SplitKey(key);
        var requestHash = Convert.FromHexString(fingerprint);
        var endpoint = GetEndpointName();

        var inserted = await _dbContext.Database.ExecuteSqlRawAsync(_claimSql, [userId, clientKey, endpoint, HashParameter(requestHash)], cancellationToken);

        if (inserted == 1)
            return IdempotencyReservation.Acquired(key, fingerprint);

        // Someone claimed this key before: either the first attempt is still running or it already answered.
        var stored = await _dbContext.Set<IdempotencyKey>()
                                     .AsNoTracking()
                                     .Where(k => k.UserId == userId && k.Key == clientKey)
                                     .Select(k => new IdempotencyKey
                                     {
                                         RequestHash = k.RequestHash,
                                         ResponseData = k.ResponseData,
                                         CompletedAt = k.CompletedAt,
                                         CreationDate = k.CreationDate,
                                     })
                                     .FirstOrDefaultAsync(cancellationToken);

        // The row was pruned between the two statements; let the request through rather than blocking it.
        if (stored == null)
            return IdempotencyReservation.Acquired(key, fingerprint);

        var storedFingerprint = stored.RequestHash == null ? null : Convert.ToHexString(stored.RequestHash);

        // The filter answers another fingerprint with "key reused", whatever the state is.
        if (storedFingerprint != fingerprint)
            return IdempotencyReservation.InProgress(key, storedFingerprint);

        if (stored.CompletedAt.HasValue && stored.ResponseData != null)
            return IdempotencyReservation.Completed(key, storedFingerprint, new IdempotentResponse
            {
                StatusCode = StatusCodes.Status200OK,
                ContentType = _replayContentType,
                Body = Encoding.UTF8.GetBytes(stored.ResponseData)
            });

        var takenOver = await _dbContext.Database.ExecuteSqlRawAsync(_takeOverSql, [userId, clientKey, endpoint, HashParameter(requestHash), $"{(long)duration.TotalSeconds} seconds"], cancellationToken);

        if (takenOver == 1)
        {
            _logger.LogWarning("Took over an abandoned idempotency claim on {Endpoint}.", endpoint);

            return IdempotencyReservation.Acquired(key, fingerprint);
        }

        return IdempotencyReservation.InProgress(key, storedFingerprint);
    }

    /// <inheritdoc/>
    public async Task<bool> CompleteAsync(IdempotencyReservation reservation, IdempotentResponse response, TimeSpan retentionPeriod, CancellationToken cancellationToken)
    {
        // Larger than IdempotencyOptions.MaxResponseBodySize. A retry of such a request is answered with "in progress".
        if (response.Body == null)
        {
            _logger.LogWarning("The idempotent response on {Endpoint} is too large; it is not stored for replay.", GetEndpointName());

            return true;
        }

        // The table holds JSON only; an endpoint that answers with anything else is not replayed.
        if (response.ContentType?.StartsWith(MediaTypeNames.Application.Json, StringComparison.OrdinalIgnoreCase) != true)
            return await ReleaseAsync(reservation, cancellationToken);

        var (userId, clientKey) = IdempotentRequest.SplitKey(reservation.Key);

        return await _dbContext.Database.ExecuteSqlRawAsync(_completeSql, [userId, clientKey, Encoding.UTF8.GetString(response.Body)], cancellationToken) == 1;
    }

    /// <inheritdoc/>
    public async Task<bool> ReleaseAsync(IdempotencyReservation reservation, CancellationToken cancellationToken)
    {
        var (userId, clientKey) = IdempotentRequest.SplitKey(reservation.Key);

        return await _dbContext.Database.ExecuteSqlRawAsync(_releaseSql, [userId, clientKey], cancellationToken) == 1;
    }

    private string GetEndpointName()
    {
        var httpContext = _httpContextAccessor.HttpContext;

        return IdempotentRequest.GetEndpointName(httpContext.Request.Method, httpContext.GetEndpoint()?.Metadata.GetMetadata<ActionDescriptor>());
    }

    // bytea has no implicit text form, so the hash is bound as an explicitly typed parameter.
    private static NpgsqlParameter HashParameter(byte[] requestHash) => new() { NpgsqlDbType = NpgsqlDbType.Bytea, Value = requestHash };
}
