using System.Xml.Linq;

namespace EInvoiceExplainer.Xml;

/// <summary>
/// Adds up lines, allowances and charges by VAT category and by category and rate. Calculated once per
/// document, so checking many breakdown rows does not mean re-reading every line each time.
/// </summary>
internal sealed class VatSums
{
    private readonly Lazy<Dictionary<(string Category, decimal? Rate), Sum>> _sums;
    private readonly HashSet<string> _unreadableRates = [];

    public VatSums(UblDocument document) => _sums = new(() => Calculate(document));

    /// <summary>Lines plus charges minus allowances, and how many of each contributed.</summary>
    public sealed record Sum(decimal Net, int Items, bool IsComplete);

    /// <summary>Sum for a category at one rate, or at any rate when <paramref name="rate"/> is null.</summary>
    public Sum For(string category, decimal? rate = null) =>
        _sums.Value.TryGetValue((category, rate), out var sum) ? sum with { IsComplete = sum.IsComplete && !HasBadRate(category, rate) }
            : new Sum(0, 0, !HasBadRate(category, rate));

    /// <summary>With an unreadable rate somewhere in the category, no sum for a specific rate can be trusted.</summary>
    private bool HasBadRate(string category, decimal? rate) => rate is not null && _unreadableRates.Contains(category);

    /// <summary>The VAT category code of a tax category element, or an empty string when it is not about VAT.</summary>
    public static string CategoryOf(XElement? taxCategory) => IsVat(taxCategory) ? taxCategory!.TextAt("cbc:ID") : "";

    /// <summary>True when the element's tax scheme is VAT.</summary>
    public static bool IsVat(XElement? element) =>
        string.Equals(element?.TextAt("cac:TaxScheme/cbc:ID"), "VAT", StringComparison.OrdinalIgnoreCase);

    private Dictionary<(string, decimal?), Sum> Calculate(UblDocument document)
    {
        var sums = new Dictionary<(string, decimal?), Sum>();

        foreach (var line in document.Lines)
            Add(line.All("cac:Item/cac:ClassifiedTaxCategory"), line.NumberAt("cbc:LineExtensionAmount"));
        foreach (var charge in document.Charges)
            Add(charge.All("cac:TaxCategory"), charge.NumberAt("cbc:Amount"));
        foreach (var allowance in document.Allowances)
            Add(allowance.All("cac:TaxCategory"), -allowance.NumberAt("cbc:Amount"));

        return sums;

        void Add(IEnumerable<XElement> taxCategories, decimal? amount)
        {
            // A missing tax scheme has its own rule (BR-32, BR-37, BR-CO-04). Counting the amount anyway avoids
            // a second, misleading message about the sums.
            if (taxCategories.FirstOrDefault() is not { } taxCategory)
                return;
            var category = taxCategory.TextAt("cbc:ID");
            AddTo((category, null), amount);
            if (taxCategory.NumberAt("cbc:Percent") is { } rate)
                AddTo((category, rate), amount);
            else if (taxCategory.Has("cbc:Percent"))
                _unreadableRates.Add(category);
        }

        void AddTo((string, decimal?) key, decimal? amount)
        {
            var sum = sums.GetValueOrDefault(key, new Sum(0, 0, true));
            sums[key] = new Sum(sum.Net + (amount ?? 0), sum.Items + 1, sum.IsComplete && amount is not null);
        }
    }
}
