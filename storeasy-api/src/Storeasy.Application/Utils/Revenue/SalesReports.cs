using System.Globalization;
using System.IO.Compression;
using Storeasy.Application.Utils.Analytics;

namespace Storeasy.Application.Utils.Revenue;

/// <summary>
/// One parsed sales line, before it is matched to a store record.
/// </summary>
/// <param name="Date">Sales day.</param>
/// <param name="Country">Buyer country (ISO 3166 alpha-2).</param>
/// <param name="ProductType">What was sold.</param>
/// <param name="AppExternalId">The app's store id when the line names it (Apple Identifier of an app, Play package name).</param>
/// <param name="ParentSku">The SKU of the app an in-app purchase belongs to (App Store).</param>
/// <param name="Sku">The product's SKU.</param>
/// <param name="Units">Units (refunds negative).</param>
/// <param name="CustomerCurrency">Currency the customer paid in.</param>
/// <param name="CustomerAmount">What the customers paid.</param>
/// <param name="ProceedsCurrency">Currency of the proceeds.</param>
/// <param name="ProceedsAmount">Proceeds.</param>
/// <param name="Estimated">Whether the proceeds are estimated.</param>
public sealed record SalesLine(DateOnly Date,
                               string Country,
                               RevenueProductType ProductType,
                               string AppExternalId,
                               string ParentSku,
                               string Sku,
                               long Units,
                               string CustomerCurrency,
                               decimal CustomerAmount,
                               string ProceedsCurrency,
                               decimal ProceedsAmount,
                               bool Estimated);

/// <summary>
/// Parses the stores' sales reports into <see cref="SalesLine"/>s. Columns are found by header name, so a moved column
/// still reads and a missing one fails loudly.
/// <list type="bullet">
/// <item>App Store Connect Sales and Trends, <c>SALES</c> <c>SUMMARY</c> <c>DAILY</c> (gzip, tab separated): Begin Date
/// (MM/DD/YYYY), Product Type Identifier, Units, Developer Proceeds (per unit), Customer Price, Customer Currency, Currency
/// of Proceeds, Country Code, Apple Identifier, SKU, Parent Identifier
/// (developer.apple.com/help/app-store-connect/reference/summary-sales-report). Updates (7, 7F, 7T, F7), redownloads (3,
/// 3F) and restored purchases (IA3) are not sales and are skipped. Units carry the sign of a refund, so amounts are the
/// units times the absolute per unit price.</item>
/// <item>Google Play estimated sales report <c>sales/salesreport_YYYYMM.zip</c> (comma separated): Order Charged Date,
/// Financial Status, Product Type, Package ID, SKU ID, Currency of Sale, Item Price, Country of Buyer
/// (support.google.com/googleplay/android-developer/answer/6135870). Proceeds are estimated with the service fee rate.</item>
/// <item>Google Play earnings report <c>earnings/earnings_YYYYMM.zip</c>: Transaction Date (MMM D, YYYY, Pacific time),
/// Transaction Type, Product Type, Package ID, SKU ID, Buyer Country, Buyer Currency, Amount (Buyer Currency), Merchant
/// Currency, Amount (Merchant Currency). The proceeds are the sum of every line (charges, Google fees, taxes, refunds).</item>
/// </list>
/// </summary>
public static class SalesReports
{
    private static readonly string[] _usDateFormats = ["MM/dd/yyyy", "M/d/yyyy"];
    private static readonly string[] _earningsDateFormats = ["MMM d, yyyy", "MMM dd, yyyy", "yyyy-MM-dd"];

    /// <summary>
    /// The App Store product type of a Product Type Identifier; null for lines that are not sales (updates, redownloads,
    /// restored purchases).
    /// </summary>
    public static RevenueProductType? AppleProductType(string identifier) => identifier?.Trim().ToUpperInvariant() switch
    {
        "1" or "1F" or "1T" or "F1" or "1E" or "1EP" or "1EU" or "1-B" or "F1-B" => RevenueProductType.App,
        "IA1" or "IA1-M" or "FI1" => RevenueProductType.InApp,
        "IA9" or "IA9-M" or "IAY" or "IAY-M" => RevenueProductType.Subscription,
        "7" or "7F" or "7T" or "F7" or "3" or "3F" or "IA3" or null or "" => null,
        _ => RevenueProductType.Other,
    };

    /// <summary>
    /// The Play product type of a report's Product Type cell (subscription, one-time product, paid app).
    /// </summary>
    public static RevenueProductType PlayProductType(string value)
    {
        var text = (value ?? string.Empty).ToLowerInvariant();

        if (text.Contains("subscription", StringComparison.Ordinal))
            return RevenueProductType.Subscription;

        if (text.Contains("paid", StringComparison.Ordinal) || text == "app")
            return RevenueProductType.App;

        return text.Length == 0 ? RevenueProductType.Other : RevenueProductType.InApp;
    }

    /// <summary>
    /// Parses an App Store Connect daily summary sales report.
    /// </summary>
    public static List<SalesLine> ParseAppleSummary(string text)
    {
        var table = DelimitedText.Parse(text ?? string.Empty);

        if (table.Rows.Count == 0)
            return [];

        var begin = Required(table, "Begin Date");
        var type = Required(table, "Product Type Identifier");
        var units = Required(table, "Units");
        var proceeds = Required(table, "Developer Proceeds", "Developer Proceeds (per unit)");
        var price = Required(table, "Customer Price");
        var customerCurrency = Required(table, "Customer Currency");
        var proceedsCurrency = Required(table, "Currency of Proceeds");
        var country = Required(table, "Country Code");
        var appleId = Required(table, "Apple Identifier");
        var sku = table.Column("SKU");
        var parent = table.Column("Parent Identifier");
        var lines = new List<SalesLine>();

        foreach (var row in table.Rows)
        {
            if (AppleProductType(DelimitedText.Cell(row, type)) is not RevenueProductType productType)
                continue;

            var count = (long)Math.Round(Number(DelimitedText.Cell(row, units)));
            var parentSku = Blank(DelimitedText.Cell(row, parent));

            lines.Add(new SalesLine(UsDate(DelimitedText.Cell(row, begin)),
                                    Country(DelimitedText.Cell(row, country)),
                                    productType,
                                    productType == RevenueProductType.App || parentSku == null ? Blank(DelimitedText.Cell(row, appleId)) : null,
                                    parentSku,
                                    Blank(DelimitedText.Cell(row, sku)),
                                    count,
                                    Currency(DelimitedText.Cell(row, customerCurrency)),
                                    count * Math.Abs(Number(DelimitedText.Cell(row, price))),
                                    Currency(DelimitedText.Cell(row, proceedsCurrency)),
                                    count * Math.Abs(Number(DelimitedText.Cell(row, proceeds))),
                                    false));
        }

        return lines;
    }

    /// <summary>
    /// Parses a Google Play estimated sales report (the CSV inside <c>salesreport_YYYYMM.zip</c>); proceeds are estimated as
    /// the item price less <paramref name="serviceFeeRate"/>.
    /// </summary>
    public static List<SalesLine> ParsePlaySales(string text, decimal serviceFeeRate)
    {
        var table = DelimitedText.Parse(text ?? string.Empty);

        if (table.Rows.Count == 0)
            return [];

        var date = Required(table, "Order Charged Date");
        var status = Required(table, "Financial Status");
        var type = Required(table, "Product Type");
        var package = Required(table, "Package ID");
        var sku = Required(table, "SKU ID");
        var currency = Required(table, "Currency of Sale");
        var price = Required(table, "Item Price");
        var country = Required(table, "Country of Buyer");
        var lines = new List<SalesLine>();

        foreach (var row in table.Rows)
        {
            var state = (DelimitedText.Cell(row, status) ?? string.Empty).ToLowerInvariant();
            var refund = state.Contains("refund", StringComparison.Ordinal) || state.Contains("chargeback", StringComparison.Ordinal);
            var partial = state.Contains("partial", StringComparison.Ordinal);
            var amount = Math.Abs(Number(DelimitedText.Cell(row, price))) * (refund ? -1 : 1);
            var buyerCurrency = Currency(DelimitedText.Cell(row, currency));

            if (!DateOnly.TryParseExact(DelimitedText.Cell(row, date), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
                throw new FormatException($"The sales report has a charge date that is not YYYY-MM-DD: '{DelimitedText.Cell(row, date)}'.");

            lines.Add(new SalesLine(day,
                                    Country(DelimitedText.Cell(row, country)),
                                    PlayProductType(DelimitedText.Cell(row, type)),
                                    Blank(DelimitedText.Cell(row, package)),
                                    null,
                                    Blank(DelimitedText.Cell(row, sku)),
                                    partial ? 0 : refund ? -1 : 1,
                                    buyerCurrency,
                                    amount,
                                    buyerCurrency,
                                    Math.Round(amount * (1 - serviceFeeRate), 4),
                                    true));
        }

        return lines;
    }

    /// <summary>
    /// Parses a Google Play earnings report (the CSV inside <c>earnings_YYYYMM.zip</c>).
    /// </summary>
    public static List<SalesLine> ParsePlayEarnings(string text)
    {
        var table = DelimitedText.Parse(text ?? string.Empty);

        if (table.Rows.Count == 0)
            return [];

        var date = Required(table, "Transaction Date");
        var transaction = Required(table, "Transaction Type");
        var type = Required(table, "Product Type");
        var package = Required(table, "Package ID");
        var sku = Required(table, "SKU ID");
        var country = Required(table, "Buyer Country");
        var buyerCurrency = Required(table, "Buyer Currency");
        var buyerAmount = Required(table, "Amount (Buyer Currency)");
        var merchantCurrency = Required(table, "Merchant Currency");
        var merchantAmount = Required(table, "Amount (Merchant Currency)");
        var lines = new List<SalesLine>();

        foreach (var row in table.Rows)
        {
            var kind = (DelimitedText.Cell(row, transaction) ?? string.Empty).ToLowerInvariant();
            var charge = kind.StartsWith("charge", StringComparison.Ordinal);
            var refund = kind.Contains("refund", StringComparison.Ordinal);

            if (!DateOnly.TryParseExact(DelimitedText.Cell(row, date), _earningsDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var day))
                throw new FormatException($"The earnings report has a transaction date that cannot be read: '{DelimitedText.Cell(row, date)}'.");

            lines.Add(new SalesLine(day,
                                    Country(DelimitedText.Cell(row, country)),
                                    PlayProductType(DelimitedText.Cell(row, type)),
                                    Blank(DelimitedText.Cell(row, package)),
                                    null,
                                    Blank(DelimitedText.Cell(row, sku)),
                                    charge ? refund ? -1 : 1 : 0,
                                    Currency(DelimitedText.Cell(row, buyerCurrency)),
                                    charge ? Number(DelimitedText.Cell(row, buyerAmount)) : 0,
                                    Currency(DelimitedText.Cell(row, merchantCurrency)),
                                    Number(DelimitedText.Cell(row, merchantAmount)),
                                    false));
        }

        return lines;
    }

    /// <summary>
    /// Adds up lines of the same day, country, product, app and currencies.
    /// </summary>
    public static List<SalesLine> Combine(IEnumerable<SalesLine> lines)
        => [.. lines.GroupBy(l => (l.Date, l.Country, l.ProductType, l.AppExternalId, l.ParentSku, l.Sku, l.CustomerCurrency, l.ProceedsCurrency, l.Estimated))
                    .Select(g => g.First() with
                    {
                        Units = g.Sum(l => l.Units),
                        CustomerAmount = g.Sum(l => l.CustomerAmount),
                        ProceedsAmount = g.Sum(l => l.ProceedsAmount),
                    })];

    /// <summary>
    /// The text of the first CSV file in a zip archive (the Play reports); null when there is none.
    /// </summary>
    public static string ReadZip(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var entry = archive.Entries.FirstOrDefault(e => e.Name.EndsWith(".csv", StringComparison.OrdinalIgnoreCase));

        if (entry == null)
            return null;

        using var input = entry.Open();
        using var buffer = new MemoryStream();

        input.CopyTo(buffer);

        return DelimitedText.Decode(buffer.ToArray());
    }

    /// <summary>
    /// The Play monthly file of a month: <c>sales/salesreport_YYYYMM.zip</c>.
    /// </summary>
    public static string PlaySalesFile(DateOnly month) => $"sales/salesreport_{month:yyyyMM}.zip";

    /// <summary>
    /// The Play monthly earnings file of a month: <c>earnings/earnings_YYYYMM.zip</c>.
    /// </summary>
    public static string PlayEarningsFile(DateOnly month) => $"earnings/earnings_{month:yyyyMM}.zip";

    internal static int Required(DelimitedText table, params string[] names)
    {
        var column = table.Column(names);

        return column >= 0 ? column : throw new FormatException($"The sales report has no '{names[0]}' column.");
    }

    private static DateOnly UsDate(string text)
        => DateOnly.TryParseExact(text, _usDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : throw new FormatException($"The sales report has a date that is not MM/DD/YYYY: '{text}'.");

    internal static decimal Number(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;

        var clean = text.Trim().Replace(" ", string.Empty, StringComparison.Ordinal);

        // "1,234.56" (thousands) or "1234,56" (decimal comma): a comma before a dot, or several commas, are thousands.
        clean = clean.Contains('.', StringComparison.Ordinal) || clean.Count(c => c == ',') > 1
            ? clean.Replace(",", string.Empty, StringComparison.Ordinal)
            : clean.Replace(',', '.');

        return decimal.TryParse(clean, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new FormatException($"The sales report has an amount that is not a number: '{text}'.");
    }

    internal static string Currency(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim().ToUpperInvariant()[..Math.Min(3, text.Trim().Length)];

    private static string Country(string text) => string.IsNullOrWhiteSpace(text) ? "ZZ" : text.Trim().ToUpperInvariant()[..Math.Min(2, text.Trim().Length)];

    internal static string Blank(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
