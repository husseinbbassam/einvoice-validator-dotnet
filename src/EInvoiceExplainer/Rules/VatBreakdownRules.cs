using EInvoiceExplainer.Xml;
using static EInvoiceExplainer.Rules.Rule;

namespace EInvoiceExplainer.Rules;

/// <summary>Structure of the VAT breakdown, for any VAT category.</summary>
internal static class VatBreakdownRules
{
    public static IReadOnlyList<Rule> All { get; } =
    [
        new("BR-CO-04", RuleGroup.Vat, "Each line has a VAT category (BT-151)", d =>
            from line in d.Lines
            where !line.All("cac:Item/cac:ClassifiedTaxCategory").Any(c => VatSums.CategoryOf(c).Length > 0)
            select new Problem(line, "The line does not say which VAT category applies.",
                "Add cac:Item/cac:ClassifiedTaxCategory with cbc:ID (for example S), cbc:Percent, and cac:TaxScheme/cbc:ID set to VAT.")),

        new("BR-CO-18", RuleGroup.Vat, "The document has a VAT breakdown (BG-23)", d =>
            When(d.VatBreakdown.Count == 0, () => new(d.Root.At("cac:TaxTotal") ?? d.Root,
                "There is no VAT breakdown.",
                "Add one cac:TaxTotal/cac:TaxSubtotal per VAT category and rate, also when no VAT is charged."))),

        Row("BR-45", "taxable amount (BT-116)", "cbc:TaxableAmount"),
        Row("BR-46", "VAT amount (BT-117)", "cbc:TaxAmount"),

        new("BR-47", RuleGroup.Vat, "Each VAT breakdown row has a VAT category (BT-118)", d =>
            from row in d.VatBreakdown
            where VatSums.CategoryOf(row.At("cac:TaxCategory")).Length == 0
            select new Problem(row, "This VAT breakdown row has no VAT category code.", "Add cac:TaxCategory with cbc:ID (for example S) and cac:TaxScheme/cbc:ID set to VAT.")),

        new("BR-48", RuleGroup.Vat, "Each VAT breakdown row has a rate (BT-119), except when out of scope of VAT", d =>
            from row in d.VatBreakdown
            where !row.Has("cac:TaxCategory/cbc:Percent") && VatSums.CategoryOf(row.At("cac:TaxCategory")) != "O"
            select new Problem(row, "This VAT breakdown row has no VAT rate.", "Add cac:TaxCategory/cbc:Percent. Use 0 when no VAT is charged.")),

        new("BR-CO-17", RuleGroup.Vat, "VAT per breakdown row = taxable amount x rate, with a tolerance of less than 1.00", VatAmountProblems),
    ];

    /// <summary>Also used for BR-S-09, which states the same calculation for the standard rate.</summary>
    public static IEnumerable<Problem> VatAmountProblems(UblDocument d)
    {
        foreach (var row in d.VatBreakdown)
        {
            if (row.NumberAt("cbc:TaxableAmount") is not { } taxable || row.NumberAt("cbc:TaxAmount") is not { } vat || Rate(row) is not { } rate)
                continue;
            // The official artefacts compare absolute values, so a wrong sign alone is not reported here.
            var expected = TotalsRules.Round(Math.Abs(taxable) * rate / 100);
            var isWrong = rate == 0 ? Math.Abs(vat) >= 0.5m : Math.Abs(Math.Abs(vat) - expected) >= 1;
            if (isWrong)
            {
                var signed = taxable < 0 ? -expected : expected;
                yield return new(row.At("cbc:TaxAmount")!,
                    $"The VAT amount is {Text.Amount(vat)}, but {Text.Percent(rate)} of {Text.Amount(taxable)} is {Text.Amount(signed)}.",
                    "Check that the rate, the taxable amount and the VAT amount belong together. Small rounding differences are tolerated, so this is more than rounding.");
            }
        }
    }

    /// <summary>Rate of a breakdown row. A row out of scope of VAT has none, which counts as zero.</summary>
    private static decimal? Rate(System.Xml.Linq.XElement row) =>
        row.Has("cac:TaxCategory/cbc:Percent") ? row.NumberAt("cac:TaxCategory/cbc:Percent")
        : VatSums.CategoryOf(row.At("cac:TaxCategory")) == "O" ? 0m
        : null;

    private static Rule Row(string id, string what, string path) =>
        new(id, RuleGroup.Vat, $"Each VAT breakdown row has a {what}", d =>
            from row in d.VatBreakdown
            where !row.Has(path)
            select new Problem(row, $"This VAT breakdown row has no {what}.", $"Add {path} inside cac:TaxSubtotal."));
}
