using System.Globalization;
using System.Xml.Linq;

namespace EInvoiceExplainer.Xml;

/// <summary>
/// UBL names and small helpers for walking the XML. Paths look like XPath but support only
/// child steps: <c>cac:Party/cac:PostalAddress/cbc:CityName</c>.
/// </summary>
internal static class Ubl
{
    public static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    public static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    public static readonly XName Invoice = XName.Get("Invoice", "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2");
    public static readonly XName CreditNote = XName.Get("CreditNote", "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2");

    /// <summary>Largest amount or quantity handled. Keeps every calculation inside the range of decimal.</summary>
    public const decimal MaxNumber = 1_000_000_000_000_000m;

    /// <summary>Largest percentage handled, for the same reason.</summary>
    public const decimal MaxPercent = 1000m;

    public static IEnumerable<XElement> All(this XElement element, string path)
    {
        IEnumerable<XElement> current = [element];
        foreach (var step in path.Split('/'))
            current = current.Elements(Name(step));
        return current;
    }

    public static XElement? At(this XElement element, string path) => element.All(path).FirstOrDefault();

    /// <summary>Trimmed text of the first match, or an empty string.</summary>
    public static string TextAt(this XElement element, string path) => element.At(path)?.Value.Trim() ?? "";

    /// <summary>True when at least one match has text. An empty element counts as missing.</summary>
    public static bool Has(this XElement element, string path) => element.All(path).Any(e => !string.IsNullOrWhiteSpace(e.Value));

    /// <summary>Number in the first match, or null when it is missing or not a usable number.</summary>
    public static decimal? NumberAt(this XElement element, string path) => element.At(path) is { } match ? NumberIn(match) : null;

    /// <summary>Number in this element, or null when it is not usable.</summary>
    public static decimal? NumberIn(XElement element)
    {
        var limit = element.Name.LocalName is "Percent" or "MultiplierFactorNumeric" ? MaxPercent : MaxNumber;
        return ParseNumber(element.Value) is { } number && Math.Abs(number) <= limit ? number : null;
    }

    /// <summary>Parses the XML Schema decimal format: digits with an optional sign and decimal point.</summary>
    public static decimal? ParseNumber(string text)
    {
        // Decimal holds 28 significant digits. Longer input would be rounded silently, so refuse it.
        if (text.Count(char.IsAsciiDigit) > 28)
            return null;
        const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint
            | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;
        return decimal.TryParse(text, style, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    /// <summary>Parses an XML Schema date, ignoring an optional time zone such as Z or +01:00.</summary>
    public static DateOnly? ParseDate(string text)
    {
        text = text.Trim();
        if (text.Length < 10)
            return null;
        var zone = text[10..];
        var zoneIsValid = zone is "" or "Z"
            || (zone.Length == 6 && zone[0] is '+' or '-' && TimeOnly.TryParseExact(zone[1..], "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _));
        return zoneIsValid && DateOnly.TryParseExact(text[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    private static XName Name(string step) => step.StartsWith("cac:", StringComparison.Ordinal) ? Cac + step[4..]
        : step.StartsWith("cbc:", StringComparison.Ordinal) ? Cbc + step[4..]
        : throw new ArgumentException($"Path step '{step}' must start with cac: or cbc:.");
}
