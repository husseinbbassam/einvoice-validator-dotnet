using System.Xml.Linq;
using EInvoiceExplainer.Xml;

namespace EInvoiceExplainer.Rules;

/// <summary>Amounts have at most two decimals. Prices and quantities may have more.</summary>
internal static class DecimalRules
{
    public static IReadOnlyList<Rule> All { get; } =
    [
        Amounts("BR-DEC-01", "document allowance amounts (BT-92)", d => d.Allowances.SelectMany(e => e.All("cbc:Amount"))),
        Amounts("BR-DEC-02", "document allowance base amounts (BT-93)", d => d.Allowances.SelectMany(e => e.All("cbc:BaseAmount"))),
        Amounts("BR-DEC-05", "document charge amounts (BT-99)", d => d.Charges.SelectMany(e => e.All("cbc:Amount"))),
        Amounts("BR-DEC-06", "document charge base amounts (BT-100)", d => d.Charges.SelectMany(e => e.All("cbc:BaseAmount"))),
        Total("BR-DEC-09", "the sum of line net amounts (BT-106)", "cbc:LineExtensionAmount"),
        Total("BR-DEC-10", "the allowance total (BT-107)", "cbc:AllowanceTotalAmount"),
        Total("BR-DEC-11", "the charge total (BT-108)", "cbc:ChargeTotalAmount"),
        Total("BR-DEC-12", "the total without VAT (BT-109)", "cbc:TaxExclusiveAmount"),
        Amounts("BR-DEC-13", "total VAT in the invoice currency (BT-110)", d => VatTotals(d, d.Currency)),
        Total("BR-DEC-14", "the total with VAT (BT-112)", "cbc:TaxInclusiveAmount"),
        Amounts("BR-DEC-15", "total VAT in the accounting currency (BT-111)", d => VatTotals(d, d.Root.TextAt("cbc:TaxCurrencyCode"))),
        Total("BR-DEC-16", "the prepaid amount (BT-113)", "cbc:PrepaidAmount"),
        Total("BR-DEC-17", "the rounding amount (BT-114)", "cbc:PayableRoundingAmount"),
        Total("BR-DEC-18", "the amount due (BT-115)", "cbc:PayableAmount"),
        Amounts("BR-DEC-19", "taxable amounts in the VAT breakdown (BT-116)", d => d.VatBreakdown.SelectMany(e => e.All("cbc:TaxableAmount"))),
        Amounts("BR-DEC-20", "VAT amounts in the VAT breakdown (BT-117)", d => d.VatBreakdown.SelectMany(e => e.All("cbc:TaxAmount"))),
        Amounts("BR-DEC-23", "line net amounts (BT-131)", d => d.Lines.SelectMany(e => e.All("cbc:LineExtensionAmount"))),
        Amounts("BR-DEC-24", "line allowance amounts (BT-136)", d => d.LineAllowances.SelectMany(e => e.All("cbc:Amount"))),
        Amounts("BR-DEC-25", "line allowance base amounts (BT-137)", d => d.LineAllowances.SelectMany(e => e.All("cbc:BaseAmount"))),
        Amounts("BR-DEC-27", "line charge amounts (BT-141)", d => d.LineCharges.SelectMany(e => e.All("cbc:Amount"))),
        Amounts("BR-DEC-28", "line charge base amounts (BT-142)", d => d.LineCharges.SelectMany(e => e.All("cbc:BaseAmount"))),
    ];

    private static IEnumerable<XElement> VatTotals(UblDocument d, string currency) =>
        d.Root.All("cac:TaxTotal/cbc:TaxAmount").Where(e => currency.Length > 0 && e.Attribute("currencyID")?.Value.Trim() == currency);

    private static Rule Total(string id, string what, string path) => Amounts(id, what, d => d.Totals?.All(path) ?? []);

    private static Rule Amounts(string id, string what, Func<UblDocument, IEnumerable<XElement>> select) =>
        new(id, RuleGroup.Decimals, $"At most two decimals in {what}", d =>
            from e in @select(d)
            let decimals = e.Value.Trim() is var text && text.IndexOf('.') is >= 0 and var dot ? text.Length - dot - 1 : 0
            where decimals > 2
            select new Problem(e,
                $"{e.Name.LocalName} is {Text.Quote(e.Value.Trim())}, which has {decimals} decimals. At most 2 are allowed, and trailing zeros count.",
                "Round the amount to 2 decimals before writing it, then recalculate the totals from the rounded values."));
}
