using System.Xml.Linq;
using EInvoiceExplainer.Xml;

namespace EInvoiceExplainer.Rules;

/// <summary>Information each invoice line must carry.</summary>
internal static class LineRules
{
    public static IReadOnlyList<Rule> All { get; } =
    [
        Line("BR-21", "Each line has an identifier (BT-126)", (_, l) => !l.Has("cbc:ID"),
            "The line has no identifier.", _ => "Add cbc:ID, usually a line number such as 1, 2, 3."),
        Line("BR-22", "Each line has a quantity (BT-129)", (d, l) => !l.Has(d.QuantityName),
            "The line has no quantity.", d => $"Add {d.QuantityName} with a unitCode attribute."),
        Line("BR-23", "Each line quantity has a unit (BT-130)", (d, l) => string.IsNullOrWhiteSpace(l.At(d.QuantityName)?.Attribute("unitCode")?.Value),
            "The quantity has no unit, so it is unclear what is being counted.", d => $"Add a unitCode attribute to {d.QuantityName}, for example C62 (piece), HUR (hour) or KGM (kilogram)."),
        Line("BR-24", "Each line has a net amount (BT-131)", (_, l) => !l.Has("cbc:LineExtensionAmount"),
            "The line has no net amount.", _ => "Add cbc:LineExtensionAmount: quantity times net price, plus line charges, minus line allowances, without VAT."),
        Line("BR-25", "Each line has an item name (BT-153)", (_, l) => !l.Has("cac:Item/cbc:Name"),
            "The line does not name the item.", _ => "Add cac:Item/cbc:Name with a short name of the goods or service."),
        Line("BR-26", "Each line has a net price (BT-146)", (_, l) => !l.Has("cac:Price/cbc:PriceAmount"),
            "The line has no item price.", _ => "Add cac:Price/cbc:PriceAmount with the price without VAT, after any item discount."),

        new("BR-27", RuleGroup.MandatoryFields, "Net item prices are not negative (BT-146)", d => NegativePrice(d, "cac:Price/cbc:PriceAmount", "net")),
        new("BR-28", RuleGroup.MandatoryFields, "Gross item prices are not negative (BT-148)", d => NegativePrice(d, "cac:Price/cac:AllowanceCharge/cbc:BaseAmount", "gross")),

        new("BR-30", RuleGroup.MandatoryFields, "A line period does not end before it starts (BT-134, BT-135)", d =>
            d.Lines.SelectMany(l => l.All("cac:InvoicePeriod")).Where(EndsBeforeStart).Select(PeriodOrderProblem)),
        new("BR-CO-20", RuleGroup.MandatoryFields, "A line period (BG-26) has a start date or an end date", d =>
            from e in d.Lines.SelectMany(l => l.All("cac:InvoicePeriod"))
            where !e.Has("cbc:StartDate") && !e.Has("cbc:EndDate")
            select new Problem(e, "The line period has neither a start date nor an end date.", "Add cbc:StartDate, cbc:EndDate or both, or remove cac:InvoicePeriod from the line.")),

        new("BR-54", RuleGroup.MandatoryFields, "Each item attribute (BG-32) has a name and a value (BT-160, BT-161)", d =>
            from e in d.Lines.SelectMany(l => l.All("cac:Item/cac:AdditionalItemProperty"))
            where !e.Has("cbc:Name") || !e.Has("cbc:Value")
            select new Problem(e, $"An item attribute has no {(e.Has("cbc:Name") ? "value" : "name")}.", "Give the attribute both cbc:Name and cbc:Value, for example Colour and Black, or remove it.")),
        new("BR-64", RuleGroup.MandatoryFields, "A standard item identifier says which scheme it uses (BT-157)", d =>
            from e in d.Lines.SelectMany(l => l.All("cac:Item/cac:StandardItemIdentification/cbc:ID"))
            where string.IsNullOrWhiteSpace(e.Attribute("schemeID")?.Value)
            select new Problem(e, $"The standard item number {Text.Quote(e.Value)} does not say what kind of number it is.", "Add a schemeID attribute, for example 0160 for a GTIN (EAN barcode number).")),
        new("BR-65", RuleGroup.MandatoryFields, "An item classification code says which list it comes from (BT-158)", d =>
            from e in d.Lines.SelectMany(l => l.All("cac:Item/cac:CommodityClassification/cbc:ItemClassificationCode"))
            where string.IsNullOrWhiteSpace(e.Attribute("listID")?.Value)
            select new Problem(e, $"The item classification code {Text.Quote(e.Value)} does not say which code list it comes from.", "Add a listID attribute, for example STI for CPV codes or HS for customs codes.")),
    ];

    public static bool EndsBeforeStart(XElement period) =>
        Ubl.ParseDate(period.TextAt("cbc:EndDate")) < Ubl.ParseDate(period.TextAt("cbc:StartDate"));

    public static Problem PeriodOrderProblem(XElement period) => new(period,
        $"The period ends on {Text.Clean(period.TextAt("cbc:EndDate"), 20)}, before it starts on {Text.Clean(period.TextAt("cbc:StartDate"), 20)}.",
        "Correct the dates. They may have been swapped.");

    private static Rule Line(string id, string title, Func<UblDocument, XElement, bool> broken, string explanation, Func<UblDocument, string> hint) =>
        new(id, RuleGroup.MandatoryFields, title, d => d.Lines.Where(l => broken(d, l)).Select(l => new Problem(l, explanation, hint(d))));

    private static IEnumerable<Problem> NegativePrice(UblDocument d, string path, string kind) =>
        from line in d.Lines
        where line.NumberAt(path) < 0
        select new Problem(line.At(path)!,
            $"The {kind} item price is {Text.Amount(line.NumberAt(path)!.Value)}. Prices must not be negative.",
            "To give money back or correct a line, keep the price positive and make the quantity negative, or use an allowance.");
}
