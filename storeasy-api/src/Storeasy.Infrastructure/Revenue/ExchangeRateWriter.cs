using Microsoft.EntityFrameworkCore;
using Storeasy.Domain.Analytics;
using Storeasy.Infrastructure.Persistence.Context;

namespace Storeasy.Infrastructure.Revenue;

/// <summary>
/// Adds exchange rates with <c>INSERT ... ON CONFLICT DO NOTHING</c>. The rates are shared by every organization and each
/// one's sync refreshes them, so two syncs at the same time bring the same days: the second one skips them.
/// </summary>
/// <param name="dbContext"></param>
public sealed class ExchangeRateWriter(StoreasyDbContext dbContext)
{
    private const string _insertSql = """
        INSERT INTO "ExchangeRates" ("Date", "Currency", "PerEuro")
        SELECT t.d, t.c, t.r
        FROM unnest({0}::date[], {1}::text[], {2}::numeric[]) AS t(d, c, r)
        ORDER BY t.d, t.c
        ON CONFLICT ("Date", "Currency") DO NOTHING
        """;

    private readonly StoreasyDbContext _dbContext = dbContext;

    /// <summary>
    /// Adds the rates that are not stored yet and returns how many were added.
    /// </summary>
    /// <param name="rates"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<int> AddMissingAsync(IReadOnlyList<ExchangeRate> rates, CancellationToken cancellationToken)
    {
        if (rates.Count == 0)
            return 0;

        object[] parameters = [rates.Select(r => r.Date).ToArray(), rates.Select(r => r.Currency).ToArray(), rates.Select(r => r.PerEuro).ToArray()];

        return await _dbContext.Database.ExecuteSqlRawAsync(_insertSql, parameters, cancellationToken);
    }
}
