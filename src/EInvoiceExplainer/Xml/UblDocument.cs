using System.Xml;
using System.Xml.Linq;

namespace EInvoiceExplainer.Xml;

/// <summary>
/// The parts of a UBL document that several rules need, found once. Values stay in the XML so that
/// rules can tell "missing" from "empty" from "wrong", and can point at the exact element.
/// </summary>
internal sealed class UblDocument
{
    private readonly Lazy<Dictionary<XElement, int>> _positions;

    public UblDocument(XElement root)
    {
        Root = root;
        IsCreditNote = root.Name == Ubl.CreditNote;
        LineName = IsCreditNote ? "cac:CreditNoteLine" : "cac:InvoiceLine";
        QuantityName = IsCreditNote ? "cbc:CreditedQuantity" : "cbc:InvoicedQuantity";
        Lines = [.. root.All(LineName)];
        Seller = root.At("cac:AccountingSupplierParty/cac:Party");
        Buyer = root.At("cac:AccountingCustomerParty/cac:Party");
        Totals = root.At("cac:LegalMonetaryTotal");
        Currency = root.TextAt("cbc:DocumentCurrencyCode");
        VatBreakdown = [.. root.All("cac:TaxTotal/cac:TaxSubtotal")];
        Allowances = [.. root.All("cac:AllowanceCharge").Where(e => IsCharge(e) == false)];
        Charges = [.. root.All("cac:AllowanceCharge").Where(e => IsCharge(e) == true)];
        LineAllowances = [.. Lines.SelectMany(l => l.All("cac:AllowanceCharge")).Where(e => IsCharge(e) == false)];
        LineCharges = [.. Lines.SelectMany(l => l.All("cac:AllowanceCharge")).Where(e => IsCharge(e) == true)];
        VatSums = new VatSums(this);
        _positions = new(NumberSiblings);
    }

    public XElement Root { get; }
    public bool IsCreditNote { get; }
    public string LineName { get; }
    public string QuantityName { get; }
    public IReadOnlyList<XElement> Lines { get; }
    public XElement? Seller { get; }
    public XElement? Buyer { get; }
    public XElement? Totals { get; }
    public string Currency { get; }
    public IReadOnlyList<XElement> VatBreakdown { get; }
    public IReadOnlyList<XElement> Allowances { get; }
    public IReadOnlyList<XElement> Charges { get; }
    public IReadOnlyList<XElement> LineAllowances { get; }
    public IReadOnlyList<XElement> LineCharges { get; }
    public VatSums VatSums { get; }

    /// <summary>True for a charge, false for an allowance, null when the indicator is missing or invalid.</summary>
    public static bool? IsCharge(XElement allowanceCharge) => allowanceCharge.TextAt("cbc:ChargeIndicator") switch
    {
        "true" or "1" => true,
        "false" or "0" => false,
        _ => null,
    };

    /// <summary>Line and column of an element.</summary>
    public static (int Line, int Column) Position(XElement element)
    {
        IXmlLineInfo info = element;
        return (info.LineNumber, info.LinePosition);
    }

    /// <summary>Location such as <c>/Invoice/cac:InvoiceLine[2]/cbc:ID</c>. The index appears only when needed.</summary>
    public string Locate(XElement element)
    {
        var steps = element.AncestorsAndSelf().Reverse().Select(e =>
        {
            var prefix = e.Name.Namespace == Ubl.Cac ? "cac:" : e.Name.Namespace == Ubl.Cbc ? "cbc:" : "";
            var index = _positions.Value.TryGetValue(e, out var i) ? $"[{i}]" : "";
            return prefix + e.Name.LocalName + index;
        });
        return "/" + string.Join('/', steps);
    }

    /// <summary>Numbers same-name siblings once, so locating many findings stays fast on large files.</summary>
    private Dictionary<XElement, int> NumberSiblings()
    {
        var positions = new Dictionary<XElement, int>();
        foreach (var parent in Root.DescendantsAndSelf().Where(e => e.HasElements))
        {
            foreach (var siblings in parent.Elements().GroupBy(e => e.Name))
            {
                var list = siblings.ToList();
                for (var i = 0; list.Count > 1 && i < list.Count; i++)
                    positions[list[i]] = i + 1;
            }
        }

        return positions;
    }
}
