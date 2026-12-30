using EInvoiceExplainer.Xml;

namespace EInvoiceExplainer.Rules;

/// <summary>
/// The tool's own checks (EIV- IDs). An XML Schema would catch these. Without them a value such as "1,50"
/// would make the calculation rules skip the document silently.
/// </summary>
internal static class ReadingRules
{
    private static readonly HashSet<string> NumberNames =
    [
        "Amount", "BaseAmount", "PriceAmount", "TaxAmount", "TaxableAmount", "LineExtensionAmount", "TaxExclusiveAmount",
        "TaxInclusiveAmount", "AllowanceTotalAmount", "ChargeTotalAmount", "PrepaidAmount", "PayableRoundingAmount",
        "PayableAmount", "InvoicedQuantity", "CreditedQuantity", "BaseQuantity",
    ];

    private static readonly HashSet<string> DateNames =
        ["IssueDate", "DueDate", "TaxPointDate", "StartDate", "EndDate", "ActualDeliveryDate", "PaymentDueDate"];

    private const decimal MaxPercent = 1000m;

    public static IReadOnlyList<Rule> All { get; } =
    [
        new("EIV-NUM", RuleGroup.Reading, "Amounts, quantities and percentages are plain decimal numbers in a supported range", d =>
            from e in d.Root.Descendants()
            where e.Name.Namespace == Ubl.Cbc && !string.IsNullOrWhiteSpace(e.Value)
            let isPercent = e.Name.LocalName is "Percent" or "MultiplierFactorNumeric"
            where isPercent || NumberNames.Contains(e.Name.LocalName)
            let number = Ubl.ParseNumber(e.Value)
            where number is null || (isPercent && Math.Abs(number.Value) > MaxPercent)
            select new Problem(e,
                $"{e.Name.LocalName} is {Text.Quote(e.Value)}, which is not a usable number. Rules that need this value were skipped.",
                "Write digits with a dot as decimal separator and no thousands separator, currency sign or exponent, for example 1234.50.")),

        new("EIV-DATE", RuleGroup.Reading, "Dates are real calendar dates written as YYYY-MM-DD", d =>
            from e in d.Root.Descendants()
            where e.Name.Namespace == Ubl.Cbc && DateNames.Contains(e.Name.LocalName)
            where !string.IsNullOrWhiteSpace(e.Value) && Ubl.ParseDate(e.Value) is null
            select new Problem(e,
                $"{e.Name.LocalName} is {Text.Quote(e.Value)}, which is not a valid date.",
                "Write the date as YYYY-MM-DD, for example 2026-03-31.")),

        new("EIV-IND", RuleGroup.Reading, "Each allowance or charge says which of the two it is", d =>
            from e in d.Root.All("cac:AllowanceCharge").Concat(d.Lines.SelectMany(l => l.All("cac:AllowanceCharge")))
            where UblDocument.IsCharge(e) is null
            select new Problem(e,
                "This AllowanceCharge has no usable ChargeIndicator, so it is unclear whether it lowers or raises the price. It was left out of all sums.",
                "Add cbc:ChargeIndicator with the value false for an allowance (discount) or true for a charge.")),
    ];
}
