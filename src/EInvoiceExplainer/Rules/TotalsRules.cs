using System.Xml.Linq;
using EInvoiceExplainer.Xml;
using static EInvoiceExplainer.Rules.Rule;

namespace EInvoiceExplainer.Rules;

/// <summary>
/// Document totals. A calculation is skipped when one of its inputs is missing or unreadable, because another
/// rule already reports that input and a second message about the same mistake would only distract.
/// </summary>
internal static class TotalsRules
{
    public static IReadOnlyList<Rule> All { get; } =
    [
        Required("BR-12", "cbc:LineExtensionAmount", "sum of line net amounts (BT-106)"),
        Required("BR-13", "cbc:TaxExclusiveAmount", "total without VAT (BT-109)"),
        Required("BR-14", "cbc:TaxInclusiveAmount", "total with VAT (BT-112)"),
        Required("BR-15", "cbc:PayableAmount", "amount due for payment (BT-115)"),

        new("BR-CO-10", RuleGroup.Totals, "The sum of line net amounts (BT-106) equals the lines added up", LineTotal),
        new("BR-CO-11", RuleGroup.Totals, "The allowance total (BT-107) equals the document allowances added up", d =>
            AllowanceChargeTotal(d, d.Allowances, "cbc:AllowanceTotalAmount", "document allowances")),
        new("BR-CO-12", RuleGroup.Totals, "The charge total (BT-108) equals the document charges added up", d =>
            AllowanceChargeTotal(d, d.Charges, "cbc:ChargeTotalAmount", "document charges")),
        new("BR-CO-13", RuleGroup.Totals, "Total without VAT (BT-109) = line total - allowances + charges", TotalWithoutVat),
        new("BR-CO-14", RuleGroup.Totals, "Total VAT (BT-110) equals the VAT breakdown added up", TotalVat),
        new("BR-CO-15", RuleGroup.Totals, "Total with VAT (BT-112) = total without VAT + total VAT", TotalWithVat),
        new("BR-CO-16", RuleGroup.Totals, "Amount due (BT-115) = total with VAT - prepaid amount + rounding", AmountDue),
    ];

    /// <summary>
    /// Rounds to two decimals the way the official artefacts do: halves go up, towards positive infinity.
    /// It differs from Math.Round only for negative halves: -0.125 becomes -0.12.
    /// </summary>
    public static decimal Round(decimal value) => Math.Floor(value * 100 + 0.5m) / 100;

    private static Rule Required(string id, string path, string what) =>
        new(id, RuleGroup.MandatoryFields, $"The totals include the {what}", d =>
            When(d.Totals is null || !d.Totals.Has(path), () => new(d.Totals ?? d.Root,
                $"The {what} is missing.", $"Add {path} inside cac:LegalMonetaryTotal.")));

    private static IEnumerable<Problem> LineTotal(UblDocument d)
    {
        var stated = d.Totals?.NumberAt("cbc:LineExtensionAmount");
        var sum = Sum(d.Lines, "cbc:LineExtensionAmount");
        if (stated is null || sum is null || stated == Round(sum.Value))
            return [];
        return [Mismatch(d.Totals!.At("cbc:LineExtensionAmount")!, "LineExtensionAmount", stated.Value, Round(sum.Value),
            $"the net amounts of the {d.Lines.Count} line(s) add up to",
            "Correct the total or the line that is wrong. Line amounts must be without VAT, and document-level allowances and charges do not belong in this sum.")];
    }

    private static IEnumerable<Problem> AllowanceChargeTotal(UblDocument d, IReadOnlyList<XElement> items, string path, string what)
    {
        if (d.Totals is null)
            return [];
        var name = path["cbc:".Length..];
        var sum = Sum(items, "cbc:Amount");
        if (sum is null)
            return [];

        if (!d.Totals.Has(path))
        {
            return When(items.Count > 0, () => new(d.Totals,
                $"There are {items.Count} {what} worth {Text.Amount(Round(sum.Value))} in total, but {name} is missing.",
                $"Add {path} with the value {Text.Amount(Round(sum.Value))} inside cac:LegalMonetaryTotal."));
        }

        var stated = d.Totals.NumberAt(path);
        if (stated is null || stated == Round(sum.Value))
            return [];
        return [Mismatch(d.Totals.At(path)!, name, stated.Value, Round(sum.Value), $"the {items.Count} {what} add up to",
            "Correct the total, or add the missing entry. Only document-level amounts count here. Those on lines are already part of the line net amounts.")];
    }

    private static IEnumerable<Problem> TotalWithoutVat(UblDocument d)
    {
        if (d.Totals is not { } t || t.NumberAt("cbc:TaxExclusiveAmount") is not { } stated || t.NumberAt("cbc:LineExtensionAmount") is not { } lines
            || Optional(t, "cbc:AllowanceTotalAmount") is not { } allowances || Optional(t, "cbc:ChargeTotalAmount") is not { } charges)
            return [];
        var expected = Round(lines - allowances + charges);
        return When(stated != expected, () => Mismatch(t.At("cbc:TaxExclusiveAmount")!, "TaxExclusiveAmount", stated, expected,
            $"line total {Text.Amount(lines)} - allowances {Text.Amount(allowances)} + charges {Text.Amount(charges)} =",
            "Correct this total or one of the three amounts it is calculated from."));
    }

    private static IEnumerable<Problem> TotalVat(UblDocument d) =>
        from total in d.Root.All("cac:TaxTotal")
        let rows = total.All("cac:TaxSubtotal").ToList()
        where rows.Count > 0
        let stated = total.NumberAt("cbc:TaxAmount")
        let sum = Sum(rows, "cbc:TaxAmount")
        where stated is not null && sum is not null && stated != Round(sum.Value)
        select Mismatch(total.At("cbc:TaxAmount")!, "TaxTotal/TaxAmount", stated.Value, Round(sum.Value),
            $"the VAT amounts of the {rows.Count} breakdown row(s) add up to",
            "Round VAT once per breakdown row and add up the rounded amounts. Calculating VAT per line or on the grand total often gives a difference of a few cents.");

    private static IEnumerable<Problem> TotalWithVat(UblDocument d)
    {
        // Without a currency there is nothing to look up, and BR-05 already reports it.
        if (d.Currency.Length == 0)
            return [];

        var vatTotals = d.Root.All("cac:TaxTotal/cbc:TaxAmount").Where(e => e.Attribute("currencyID")?.Value.Trim() == d.Currency).ToList();
        if (vatTotals.Count != 1)
        {
            return [new(d.Root,
                $"There must be exactly one total VAT amount in the invoice currency {Text.Quote(d.Currency)}, but there are {vatTotals.Count}.",
                "Give cac:TaxTotal/cbc:TaxAmount once in the invoice currency, even when it is 0.00. A second cac:TaxTotal is only for a different VAT accounting currency.")];
        }

        if (d.Totals is not { } t || t.NumberAt("cbc:TaxInclusiveAmount") is not { } stated
            || t.NumberAt("cbc:TaxExclusiveAmount") is not { } net || Ubl.ParseNumber(vatTotals[0].Value) is not { } vat)
            return [];
        var expected = Round(net + vat);
        return When(stated != expected, () => Mismatch(t.At("cbc:TaxInclusiveAmount")!, "TaxInclusiveAmount", stated, expected,
            $"total without VAT {Text.Amount(net)} + VAT {Text.Amount(vat)} =",
            "Correct this total, the total without VAT or the VAT total. Prepayments are not deducted here but in PayableAmount."));
    }

    private static IEnumerable<Problem> AmountDue(UblDocument d)
    {
        if (d.Totals is not { } t || t.NumberAt("cbc:PayableAmount") is not { } stated || t.NumberAt("cbc:TaxInclusiveAmount") is not { } gross
            || Optional(t, "cbc:PrepaidAmount") is not { } prepaid || Optional(t, "cbc:PayableRoundingAmount") is not { } rounding)
            return [];
        var expected = Round(gross - prepaid + rounding);
        return When(stated != expected, () => Mismatch(t.At("cbc:PayableAmount")!, "PayableAmount", stated, expected,
            $"total with VAT {Text.Amount(gross)} - prepaid {Text.Amount(prepaid)} + rounding {Text.Amount(rounding)} =",
            "Correct the amount due. If something was already paid, give it in cbc:PrepaidAmount. If the amount was rounded, give the difference in cbc:PayableRoundingAmount."));
    }

    private static Problem Mismatch(XElement at, string name, decimal stated, decimal expected, string calculation, string hint) => new(at,
        $"{name} is {Text.Amount(stated)}, but {calculation} {Text.Amount(expected)}. Difference: {Text.Amount(stated - expected)}.", hint);

    /// <summary>Sum of one amount per item, or null when any of them is missing or unreadable.</summary>
    private static decimal? Sum(IEnumerable<XElement> items, string path) =>
        items.Aggregate((decimal?)0m, (sum, item) => sum + item.NumberAt(path));

    /// <summary>Zero when the optional amount is absent, null when it is present but unreadable.</summary>
    private static decimal? Optional(XElement totals, string path) => totals.Has(path) ? totals.NumberAt(path) : 0m;
}
