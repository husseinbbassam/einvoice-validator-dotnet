using System.Xml.Linq;
using EInvoiceExplainer.Xml;

namespace EInvoiceExplainer.Rules;

/// <summary>Allowances (discounts) and charges, on the document and on lines.</summary>
internal static class AllowanceChargeRules
{
    private static readonly Kind DocumentAllowance = new("document allowance", d => d.Allowances);
    private static readonly Kind DocumentCharge = new("document charge", d => d.Charges);
    private static readonly Kind LineAllowance = new("line allowance", d => d.LineAllowances);
    private static readonly Kind LineCharge = new("line charge", d => d.LineCharges);

    public static IReadOnlyList<Rule> All { get; } =
    [
        Amount("BR-31", DocumentAllowance, "BT-92"),
        Category("BR-32", DocumentAllowance, "BT-95"),
        Reason("BR-33", DocumentAllowance, "BT-97, BT-98"),
        Reason("BR-CO-21", DocumentAllowance, "BT-97, BT-98"),
        Amount("BR-36", DocumentCharge, "BT-99"),
        Category("BR-37", DocumentCharge, "BT-102"),
        Reason("BR-38", DocumentCharge, "BT-104, BT-105"),
        Reason("BR-CO-22", DocumentCharge, "BT-104, BT-105"),
        Amount("BR-41", LineAllowance, "BT-136"),
        Reason("BR-42", LineAllowance, "BT-139, BT-140"),
        Reason("BR-CO-23", LineAllowance, "BT-139, BT-140"),
        Amount("BR-43", LineCharge, "BT-141"),
        Reason("BR-44", LineCharge, "BT-144, BT-145"),
        Reason("BR-CO-24", LineCharge, "BT-144, BT-145"),
    ];

    private sealed record Kind(string Name, Func<UblDocument, IReadOnlyList<XElement>> Select);

    private static Rule Amount(string id, Kind kind, string terms) =>
        new(id, RuleGroup.MandatoryFields, $"Each {kind.Name} has an amount ({terms})", d =>
            from e in kind.Select(d)
            where !e.Has("cbc:Amount")
            select new Problem(e, $"This {kind.Name} has no amount.", "Add cbc:Amount with the amount without VAT."));

    private static Rule Category(string id, Kind kind, string terms) =>
        new(id, RuleGroup.MandatoryFields, $"Each {kind.Name} has a VAT category ({terms})", d =>
            from e in kind.Select(d)
            where !e.All("cac:TaxCategory").Any(c => VatSums.CategoryOf(c).Length > 0)
            select new Problem(e, $"This {kind.Name} does not say which VAT category it belongs to, so VAT cannot be calculated for it.",
                "Add cac:TaxCategory with cbc:ID (for example S), cbc:Percent, and cac:TaxScheme/cbc:ID set to VAT."));

    // The standard states this requirement twice, once as BR-xx and once as BR-CO-xx. Both IDs are reported
    // so that results can be matched with the official validator.
    private static Rule Reason(string id, Kind kind, string terms) =>
        new(id, RuleGroup.MandatoryFields, $"Each {kind.Name} has a reason or a reason code ({terms})", d =>
            from e in kind.Select(d)
            where !e.Has("cbc:AllowanceChargeReason") && !e.Has("cbc:AllowanceChargeReasonCode")
            select new Problem(e, $"This {kind.Name} gives no reason.",
                "Add cbc:AllowanceChargeReason (free text such as \"Volume discount\") or cbc:AllowanceChargeReasonCode."));
}
