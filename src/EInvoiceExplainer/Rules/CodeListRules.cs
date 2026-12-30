using System.Xml.Linq;
using EInvoiceExplainer.Xml;

namespace EInvoiceExplainer.Rules;

/// <summary>Values that must come from a published code list.</summary>
internal static class CodeListRules
{
    private static readonly HashSet<string> AmountNames =
    [
        "Amount", "BaseAmount", "PriceAmount", "TaxAmount", "TaxableAmount", "LineExtensionAmount", "TaxExclusiveAmount",
        "TaxInclusiveAmount", "AllowanceTotalAmount", "ChargeTotalAmount", "PrepaidAmount", "PayableRoundingAmount", "PayableAmount",
    ];

    /// <summary>A code list as named in messages, with a typical value.</summary>
    private sealed record Named(IReadOnlySet<string> Codes, string Name, string Example);

    private static readonly Named Currencies = new(CodeLists.Currencies, "currency code (ISO 4217)", "EUR");
    private static readonly Named Countries = new(CodeLists.Countries, "country code (ISO 3166-1, two letters)", "SI or DE");
    private static readonly Named VatCategories = new(CodeLists.VatCategories, "VAT category code (UNTDID 5305)", "S (standard rate), Z (zero rated), E (exempt) or AE (reverse charge)");
    private static readonly Named InvoiceTypes = new(CodeLists.InvoiceTypes, "invoice type code (UNTDID 1001)", "380 (commercial invoice)");
    private static readonly Named CreditNoteTypes = new(CodeLists.CreditNoteTypes, "credit note type code (UNTDID 1001)", "381 (credit note)");
    private static readonly Named VatPointDates = new(CodeLists.VatPointDates, "VAT point date code (UNTDID 2005)", "3 (invoice date), 35 (delivery date) or 432 (payment date)");
    private static readonly Named PaymentMeans = new(CodeLists.PaymentMeans, "payment means code (UNTDID 4461)", "58 (SEPA credit transfer)");
    private static readonly Named AllowanceReasons = new(CodeLists.AllowanceReasons, "allowance reason code (UNTDID 5189)", "95 (discount)");
    private static readonly Named ChargeReasons = new(CodeLists.ChargeReasons, "charge reason code (UNTDID 7161)", "FC (freight service)");

    public static IReadOnlyList<Rule> All { get; } =
    [
        new("BR-CL-01", RuleGroup.CodeLists, "The document type code (BT-3) is allowed for this kind of document (UNTDID 1001)", d =>
            Check(d.Root.All("cbc:InvoiceTypeCode"), InvoiceTypes)
                .Concat(Check(d.Root.All("cbc:CreditNoteTypeCode"), CreditNoteTypes))),

        new("BR-CL-03", RuleGroup.CodeLists, "Every amount has a valid currency code (ISO 4217)", d =>
            from e in d.Root.Descendants()
            where e.Name.Namespace == Ubl.Cbc && AmountNames.Contains(e.Name.LocalName)
            let currency = e.Attribute("currencyID")?.Value
            where currency is null || !CodeLists.Currencies.Contains(currency.Trim())
            select currency is null
                ? new Problem(e, $"{e.Name.LocalName} has no currency.", "Add a currencyID attribute such as currencyID=\"EUR\".")
                : NotInList(e, "currencyID", currency, Currencies)),

        new("BR-CL-04", RuleGroup.CodeLists, "The invoice currency (BT-5) is valid (ISO 4217)", d => Check(d.Root.All("cbc:DocumentCurrencyCode"), Currencies)),
        new("BR-CL-05", RuleGroup.CodeLists, "The VAT accounting currency (BT-6) is valid (ISO 4217)", d => Check(d.Root.All("cbc:TaxCurrencyCode"), Currencies)),
        new("BR-CL-06", RuleGroup.CodeLists, "The VAT point date code (BT-8) is valid (UNTDID 2005)", d =>
            Check(d.Root.All("cac:InvoicePeriod/cbc:DescriptionCode"), VatPointDates)),
        new("BR-CL-14", RuleGroup.CodeLists, "Country codes are valid (ISO 3166-1)", d =>
            Check(d.Root.Descendants(Ubl.Cac + "Country").SelectMany(e => e.All("cbc:IdentificationCode")), Countries)),
        new("BR-CL-15", RuleGroup.CodeLists, "The country of origin (BT-159) is valid (ISO 3166-1)", d =>
            Check(d.Root.Descendants(Ubl.Cac + "OriginCountry").SelectMany(e => e.All("cbc:IdentificationCode")), Countries)),
        new("BR-CL-16", RuleGroup.CodeLists, "The payment means code (BT-81) is valid (UNTDID 4461)", d =>
            Check(d.Root.All("cac:PaymentMeans/cbc:PaymentMeansCode"), PaymentMeans)),
        new("BR-CL-17", RuleGroup.CodeLists, "VAT category codes in the breakdown, allowances and charges are valid (UNTDID 5305)", d =>
            Check(d.Root.Descendants(Ubl.Cac + "TaxCategory").SelectMany(e => e.All("cbc:ID")), VatCategories)),
        new("BR-CL-18", RuleGroup.CodeLists, "VAT category codes on lines are valid (UNTDID 5305)", d =>
            Check(d.Root.Descendants(Ubl.Cac + "ClassifiedTaxCategory").SelectMany(e => e.All("cbc:ID")), VatCategories)),
        new("BR-CL-19", RuleGroup.CodeLists, "Allowance reason codes are valid (UNTDID 5189)", d =>
            Check(ReasonCodes(d.Allowances.Concat(d.LineAllowances)), AllowanceReasons)),
        new("BR-CL-20", RuleGroup.CodeLists, "Charge reason codes are valid (UNTDID 7161)", d =>
            Check(ReasonCodes(d.Charges.Concat(d.LineCharges)), ChargeReasons)),
    ];

    private static IEnumerable<XElement> ReasonCodes(IEnumerable<XElement> items) => items.SelectMany(e => e.All("cbc:AllowanceChargeReasonCode"));

    /// <summary>Empty codes are left to the rules for mandatory fields.</summary>
    private static IEnumerable<Problem> Check(IEnumerable<XElement> codes, Named list) =>
        from e in codes
        let code = e.Value.Trim()
        where code.Length > 0 && !list.Codes.Contains(code)
        select NotInList(e, e.Name.LocalName, code, list);

    private static Problem NotInList(XElement at, string name, string code, Named list)
    {
        code = code.Trim();
        return new(at, $"{name} {Text.Quote(code)} is not a valid {list.Name}.",
            Suggest(code, list.Codes) is { } suggestion
                ? $"Did you mean {suggestion}? Codes must match exactly, including capital letters."
                : $"Use a code from the list, for example {list.Example}.");
    }

    private static string? Suggest(string code, IReadOnlySet<string> list)
    {
        var candidate = code.ToUpperInvariant() switch
        {
            "UK" => "GB",
            "EL" => "GR",
            "\u20AC" or "EURO" => "EUR",
            "$" => "USD",
            "\u00A3" => "GBP",
            var upper => upper.TrimStart('0'),
        };
        return candidate != code && list.Contains(candidate) ? candidate : null;
    }
}
