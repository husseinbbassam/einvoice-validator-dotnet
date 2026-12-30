using System.Globalization;
using System.Text;

namespace EInvoiceExplainer.Xml;

/// <summary>Formats values for messages.</summary>
internal static class Text
{
    /// <summary>
    /// Quotes a value from the invoice. The invoice is untrusted, so control characters (terminal escape
    /// sequences, line breaks) are replaced and long values are cut.
    /// </summary>
    public static string Quote(string value) => $"\"{Clean(value, 60)}\"";

    public static string Clean(string value, int maxLength)
    {
        var result = new StringBuilder();
        foreach (var c in value)
        {
            if (result.Length == maxLength)
                return result.Append("...").ToString();
            var unsafeCharacter = char.IsControl(c)
                || CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
            result.Append(unsafeCharacter ? ' ' : c);
        }

        return result.ToString();
    }

    /// <summary>Always shows at least two decimals and never rounds: 1200 becomes 1200.00.</summary>
    public static string Amount(decimal value) => value.ToString("0.00##########################", CultureInfo.InvariantCulture);

    /// <summary>Shows a percentage without trailing zeros: 20.00 becomes 20%.</summary>
    public static string Percent(decimal value) => value.ToString("0.############################", CultureInfo.InvariantCulture) + "%";
}
