using EInvoiceExplainer.Xml;
using static EInvoiceExplainer.Rules.Rule;

namespace EInvoiceExplainer.Rules;

/// <summary>Information the document itself must carry.</summary>
internal static class DocumentRules
{
    public static IReadOnlyList<Rule> All { get; } =
    [
        Required("BR-01", "cbc:CustomizationID", "specification identifier (BT-24)",
            "Add cbc:CustomizationID. For the plain EN 16931 core the value is urn:cen.eu:en16931:2017. Networks such as Peppol define their own value."),
        Required("BR-02", "cbc:ID", "invoice number (BT-1)", "Add cbc:ID with the unique invoice number."),
        Required("BR-03", "cbc:IssueDate", "issue date (BT-2)", "Add cbc:IssueDate as YYYY-MM-DD."),

        new("BR-04", RuleGroup.MandatoryFields, "The document has a type code (BT-3)", d =>
            When(!d.Root.Has("cbc:InvoiceTypeCode") && !d.Root.Has("cbc:CreditNoteTypeCode"), () => new(d.Root,
                "The document does not say what type it is (BT-3).",
                d.IsCreditNote
                    ? "Add cbc:CreditNoteTypeCode. The usual value is 381 (credit note)."
                    : "Add cbc:InvoiceTypeCode. The usual value is 380 (commercial invoice)."))),

        Required("BR-05", "cbc:DocumentCurrencyCode", "invoice currency (BT-5)", "Add cbc:DocumentCurrencyCode with a three-letter ISO 4217 code such as EUR."),

        new("BR-16", RuleGroup.MandatoryFields, "The document has at least one line (BG-25)", d =>
            When(d.Lines.Count == 0, () => new(d.Root,
                "The document has no lines, so there is nothing being invoiced.",
                $"Add at least one {d.LineName} for the goods or services."))),

        new("BR-53", RuleGroup.MandatoryFields, "When a separate VAT accounting currency (BT-6) is given, total VAT is also given in it (BT-111)", d =>
            from e in d.Root.All("cbc:TaxCurrencyCode")
            let currency = e.Value.Trim()
            where !d.Root.All("cac:TaxTotal/cbc:TaxAmount").Any(a => a.Attribute("currencyID")?.Value.Trim() == currency)
            select new Problem(e,
                $"VAT is to be accounted for in {Text.Quote(currency)}, but no total VAT amount is given in that currency.",
                $"Add a second cac:TaxTotal holding only a cbc:TaxAmount with currencyID={Text.Quote(currency)}, or remove cbc:TaxCurrencyCode if VAT is accounted for in the invoice currency.")),

        new("BR-CO-03", RuleGroup.MandatoryFields, "A VAT point date (BT-7) and a VAT point date code (BT-8) are not used together", d =>
            When(d.Root.At("cbc:TaxPointDate") is not null && d.Root.At("cac:InvoicePeriod/cbc:DescriptionCode") is not null, () => new(d.Root.At("cbc:TaxPointDate")!,
                "The date VAT becomes due is given twice: as a fixed date (TaxPointDate) and as a code (InvoicePeriod/DescriptionCode). Only one is allowed.",
                "Keep cbc:TaxPointDate if you know the exact date. Otherwise keep the code and remove the date."))),

        new("BR-29", RuleGroup.MandatoryFields, "The invoicing period does not end before it starts (BT-73, BT-74)", d =>
            d.Root.All("cac:InvoicePeriod").Where(LineRules.EndsBeforeStart).Select(LineRules.PeriodOrderProblem)),

        new("BR-CO-19", RuleGroup.MandatoryFields, "An invoicing period (BG-14) has a start date, an end date or a VAT point date code", d =>
            from e in d.Root.All("cac:InvoicePeriod")
            where !e.Has("cbc:StartDate") && !e.Has("cbc:EndDate") && !e.Has("cbc:DescriptionCode")
            select new Problem(e,
                "The invoicing period is empty.",
                "Add cbc:StartDate, cbc:EndDate or both, or remove cac:InvoicePeriod.")),
    ];

    private static Rule Required(string id, string path, string what, string hint) =>
        new(id, RuleGroup.MandatoryFields, $"The document has the {what}", d =>
            When(!d.Root.Has(path), () => new(d.Root.At(path) ?? d.Root, $"The {what} is missing or empty.", hint)));
}
