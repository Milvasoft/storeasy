using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// A euro foreign exchange reference rate of the European Central Bank: how many units of <see cref="Currency"/> one euro
/// was worth on <see cref="Date"/>. Shared by every organization.
/// </summary>
[Table(TableNames.ExchangeRates)]
[Index(nameof(Date), nameof(Currency), IsUnique = true)]
public class ExchangeRate : BaseEntity<long>
{
    /// <summary>
    /// Rate day (a TARGET working day).
    /// </summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// ISO 4217 currency code.
    /// </summary>
    [MaxLength(3)]
    public string Currency { get; set; }

    /// <summary>
    /// Units of <see cref="Currency"/> per euro.
    /// </summary>
    [Column(TypeName = "numeric(18,6)")]
    public decimal PerEuro { get; set; }
}
