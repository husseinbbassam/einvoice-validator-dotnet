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

    private const string CurrencyList = "ISO 4217 currency code";
    private const string CountryList = "ISO 3166-1 two-letter country code";
    private const string CategoryList = "VAT category code (S, Z, E, AE, K, G, O, L, M or B)";

    public static IReadOnlyList<Rule> All { get; } =
    [
        new("BR-CL-01", RuleGroup.CodeLists, "The document type code (BT-3) is allowed for this kind of document (UNTDID 1001)", d =>
            Check(d.Root.All("cbc:InvoiceTypeCode"), CodeLists.InvoiceTypes, "invoice type code from UNTDID 1001 such as 380 (commercial invoice)")
                .Concat(Check(d.Root.All("cbc:CreditNoteTypeCode"), CodeLists.CreditNoteTypes, "credit note type code from UNTDID 1001 such as 381 (credit note)"))),

        new("BR-CL-03", RuleGroup.CodeLists, "Every amount has a valid currency code (ISO 4217)", d =>
            from e in d.Root.Descendants()
            where e.Name.Namespace == Ubl.Cbc && AmountNames.Contains(e.Name.LocalName)
            let currency = e.Attribute("currencyID")?.Value
            where currency is null || !CodeLists.Currencies.Contains(currency.Trim())
            select currency is null
                ? new Problem(e, $"{e.Name.LocalName} has no currency.", "Add a currencyID attribute such as currencyID=\"EUR\".")
                : NotInList(e, "currencyID", currency, CodeLists.Currencies, CurrencyList)),

        new("BR-CL-04", RuleGroup.CodeLists, "The invoice currency (BT-5) is valid (ISO 4217)", d => Check(d.Root.All("cbc:DocumentCurrencyCode"), CodeLists.Currencies, CurrencyList)),
        new("BR-CL-05", RuleGroup.CodeLists, "The VAT accounting currency (BT-6) is valid (ISO 4217)", d => Check(d.Root.All("cbc:TaxCurrencyCode"), CodeLists.Currencies, CurrencyList)),
        new("BR-CL-06", RuleGroup.CodeLists, "The VAT point date code (BT-8) is valid (UNTDID 2005)", d =>
            Check(d.Root.All("cac:InvoicePeriod/cbc:DescriptionCode"), CodeLists.VatPointDates, "VAT point date code: 3 (invoice date), 35 (delivery date) or 432 (payment date)")),
        new("BR-CL-14", RuleGroup.CodeLists, "Country codes are valid (ISO 3166-1)", d =>
            Check(d.Root.Descendants(Ubl.Cac + "Country").SelectMany(e => e.All("cbc:IdentificationCode")), CodeLists.Countries, CountryList)),
        new("BR-CL-15", RuleGroup.CodeLists, "The country of origin (BT-159) is valid (ISO 3166-1)", d =>
            Check(d.Root.Descendants(Ubl.Cac + "OriginCountry").SelectMany(e => e.All("cbc:IdentificationCode")), CodeLists.Countries, CountryList)),
        new("BR-CL-16", RuleGroup.CodeLists, "The payment means code (BT-81) is valid (UNTDID 4461)", d =>
            Check(d.Root.All("cac:PaymentMeans/cbc:PaymentMeansCode"), CodeLists.PaymentMeans, "payment means code from UNTDID 4461 such as 58 (SEPA credit transfer)")),
        new("BR-CL-17", RuleGroup.CodeLists, "VAT category codes in the breakdown, allowances and charges are valid (UNTDID 5305)", d =>
            Check(d.Root.Descendants(Ubl.Cac + "TaxCategory").SelectMany(e => e.All("cbc:ID")), CodeLists.VatCategories, CategoryList)),
        new("BR-CL-18", RuleGroup.CodeLists, "VAT category codes on lines are valid (UNTDID 5305)", d =>
            Check(d.Root.Descendants(Ubl.Cac + "ClassifiedTaxCategory").SelectMany(e => e.All("cbc:ID")), CodeLists.VatCategories, CategoryList)),
        new("BR-CL-19", RuleGroup.CodeLists, "Allowance reason codes are valid (UNTDID 5189)", d =>
            Check(ReasonCodes(d.Allowances.Concat(d.LineAllowances)), CodeLists.AllowanceReasons, "allowance reason code from UNTDID 5189 such as 95 (discount)")),
        new("BR-CL-20", RuleGroup.CodeLists, "Charge reason codes are valid (UNTDID 7161)", d =>
            Check(ReasonCodes(d.Charges.Concat(d.LineCharges)), CodeLists.ChargeReasons, "charge reason code from UNTDID 7161 such as FC (freight service)")),
    ];

    private static IEnumerable<XElement> ReasonCodes(IEnumerable<XElement> items) => items.SelectMany(e => e.All("cbc:AllowanceChargeReasonCode"));

    /// <summary>Empty codes are left to the rules for mandatory fields.</summary>
    private static IEnumerable<Problem> Check(IEnumerable<XElement> codes, IReadOnlySet<string> list, string listName) =>
        from e in codes
        let code = e.Value.Trim()
        where code.Length > 0 && !list.Contains(code)
        select NotInList(e, e.Name.LocalName, code, list, listName);

    private static Problem NotInList(XElement at, string name, string code, IReadOnlySet<string> list, string listName)
    {
        code = code.Trim();
        var suggestion = Suggest(code, list);
        return new(at, $"{name} {Text.Quote(code)} is not a valid {listName}.",
            suggestion is null ? $"Use a valid {listName}." : $"Did you mean {suggestion}? Codes must match exactly, including capital letters.");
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
