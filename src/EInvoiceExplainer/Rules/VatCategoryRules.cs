using System.Xml.Linq;
using EInvoiceExplainer.Xml;
using static EInvoiceExplainer.Rules.Rule;

namespace EInvoiceExplainer.Rules;

/// <summary>
/// The standard repeats the same ten rules for every VAT category with small variations. Here each category is
/// a row of data and the ten rules are written once.
/// </summary>
internal static class VatCategoryRules
{
    /// <summary>Which rate a category allows.</summary>
    private enum RateRule { AboveZero, Zero, Absent }

    /// <summary>Which tax registrations of the seller and buyer a category needs.</summary>
    private enum IdRule { Seller, SellerVat, SellerAndBuyer, SellerVatAndBuyerVat, NoVatNumbers }

    private sealed record Category(string Code, string Prefix, string Name, RateRule Rate, IdRule Ids, bool NeedsReason);

    private static readonly Category[] Categories =
    [
        new("S", "BR-S", "standard rated", RateRule.AboveZero, IdRule.Seller, NeedsReason: false),
        new("Z", "BR-Z", "zero rated", RateRule.Zero, IdRule.Seller, NeedsReason: false),
        new("E", "BR-E", "exempt from VAT", RateRule.Zero, IdRule.Seller, NeedsReason: true),
        new("AE", "BR-AE", "reverse charge", RateRule.Zero, IdRule.SellerAndBuyer, NeedsReason: true),
        new("K", "BR-IC", "intra-community supply", RateRule.Zero, IdRule.SellerVatAndBuyerVat, NeedsReason: true),
        new("G", "BR-G", "export outside the EU", RateRule.Zero, IdRule.SellerVat, NeedsReason: true),
        new("O", "BR-O", "not subject to VAT", RateRule.Absent, IdRule.NoVatNumbers, NeedsReason: true),
    ];

    public static IReadOnlyList<Rule> All { get; } = [.. Categories.SelectMany(TenRules), .. IntraCommunityExtras, .. OutOfScopeExtras];

    private static IEnumerable<Rule> TenRules(Category c)
    {
        var label = $"{c.Name} ({c.Code})";
        return
        [
            new($"{c.Prefix}-01", RuleGroup.Vat, $"Items that are {label} appear in the VAT breakdown", d => Breakdown(d, c)),
            new($"{c.Prefix}-02", RuleGroup.Vat, $"Lines that are {label} come with the right tax registration numbers", d => Ids(d, c, LineCategories(d), "A line")),
            new($"{c.Prefix}-03", RuleGroup.Vat, $"Document allowances that are {label} come with the right tax registration numbers", d => Ids(d, c, CategoriesOf(d.Allowances), "A document allowance")),
            new($"{c.Prefix}-04", RuleGroup.Vat, $"Document charges that are {label} come with the right tax registration numbers", d => Ids(d, c, CategoriesOf(d.Charges), "A document charge")),
            new($"{c.Prefix}-05", RuleGroup.Vat, $"Lines that are {label} have {RateText(c)}", d => Rates(c, LineCategories(d))),
            new($"{c.Prefix}-06", RuleGroup.Vat, $"Document allowances that are {label} have {RateText(c)}", d => Rates(c, CategoriesOf(d.Allowances))),
            new($"{c.Prefix}-07", RuleGroup.Vat, $"Document charges that are {label} have {RateText(c)}", d => Rates(c, CategoriesOf(d.Charges))),
            new($"{c.Prefix}-08", RuleGroup.Vat, $"The taxable amount for {label} equals the matching lines, allowances and charges", d => TaxableAmounts(d, c)),
            new($"{c.Prefix}-09", RuleGroup.Vat, c.Rate == RateRule.AboveZero ? $"The VAT amount for {label} is taxable amount x rate" : $"The VAT amount for {label} is zero", d => VatAmounts(d, c)),
            new($"{c.Prefix}-10", RuleGroup.Vat, c.NeedsReason ? $"The breakdown row for {label} gives a reason for not charging VAT" : $"The breakdown row for {label} gives no exemption reason", d => Reasons(d, c)),
        ];
    }

    private static Rule[] IntraCommunityExtras =>
    [
        new("BR-IC-11", RuleGroup.Vat, "An intra-community supply (K) has a delivery date or an invoicing period (BT-72, BG-14)", d =>
            from row in Rows(d, "K").Take(1)
            where !d.Root.Has("cac:Delivery/cbc:ActualDeliveryDate") && d.Root.All("cac:InvoicePeriod").All(p => !p.HasElements)
            select new Problem(row, "Goods are supplied to another EU country without VAT, but the invoice does not say when they were delivered.",
                "Add cac:Delivery/cbc:ActualDeliveryDate, or cac:InvoicePeriod for deliveries over a period.")),
        new("BR-IC-12", RuleGroup.Vat, "An intra-community supply (K) names the country of delivery (BT-80)", d =>
            from row in Rows(d, "K").Take(1)
            where !d.Root.Has("cac:Delivery/cac:DeliveryLocation/cac:Address/cac:Country/cbc:IdentificationCode")
            select new Problem(row, "Goods are supplied to another EU country without VAT, but the invoice does not say which country they went to.",
                "Add cac:Delivery/cac:DeliveryLocation/cac:Address/cac:Country/cbc:IdentificationCode.")),
    ];

    private static Rule[] OutOfScopeExtras =>
    [
        OnlyOutOfScope("BR-O-11", "VAT breakdown row", d => d.VatBreakdown.SelectMany(r => r.All("cac:TaxCategory"))),
        OnlyOutOfScope("BR-O-12", "line", LineCategories),
        OnlyOutOfScope("BR-O-13", "document allowance", d => CategoriesOf(d.Allowances)),
        OnlyOutOfScope("BR-O-14", "document charge", d => CategoriesOf(d.Charges)),
    ];

    private static Rule OnlyOutOfScope(string id, string what, Func<UblDocument, IEnumerable<XElement>> select) =>
        new(id, RuleGroup.Vat, $"When the invoice is not subject to VAT (O), no {what} uses another VAT category", d =>
            from category in Rows(d, "O").Any() ? @select(d) : []
            let code = VatSums.CategoryOf(category)
            where code.Length > 0 && code != "O"
            select new Problem(category, $"The VAT breakdown says the invoice is not subject to VAT (O), but this {what} uses category {Text.Quote(code)}. The two cannot be mixed.",
                "Put the items that are not subject to VAT on a separate invoice, or correct the category."));

    private static IEnumerable<Problem> Breakdown(UblDocument d, Category c)
    {
        var rows = Rows(d, c.Code).ToList();
        var used = LineCategories(d).Concat(CategoriesOf(d.Allowances)).Concat(CategoriesOf(d.Charges)).FirstOrDefault(e => VatSums.CategoryOf(e) == c.Code);

        if (used is not null && rows.Count == 0)
        {
            yield return new(used, $"This item is {c.Name} ({c.Code}), but the VAT breakdown has no row for {c.Code}.",
                $"Add a cac:TaxTotal/cac:TaxSubtotal with category {c.Code}, or correct the category of this item.");
        }
        else if (c.Rate == RateRule.AboveZero && used is null && rows.Count > 0)
        {
            yield return new(rows[0], $"The VAT breakdown has a row for {c.Name} ({c.Code}), but no line, allowance or charge uses that category.",
                "Remove the row, or correct the category on the lines.");
        }
        else if (c.Rate != RateRule.AboveZero && rows.Count > 1)
        {
            yield return new(rows[1], $"The VAT breakdown has {rows.Count} rows for {c.Name} ({c.Code}). There must be exactly one, because there is only one possible rate.",
                "Merge the rows into one and add up their taxable amounts.");
        }
    }

    private static IEnumerable<Problem> Ids(UblDocument d, Category c, IEnumerable<XElement> categories, string what)
    {
        var used = categories.FirstOrDefault(e => VatSums.CategoryOf(e) == c.Code);
        if (used is null)
            return [];

        var representatives = d.Root.All("cac:TaxRepresentativeParty").ToList();
        var sellerVat = PartyRules.HasVatNumber(d.Seller) || representatives.Any(PartyRules.HasVatNumber);
        var sellerAny = sellerVat || (d.Seller?.Has("cac:PartyTaxScheme/cbc:CompanyID") ?? false);
        var buyerVat = PartyRules.HasVatNumber(d.Buyer);
        var buyerAny = buyerVat || (d.Buyer?.Has("cac:PartyLegalEntity/cbc:CompanyID") ?? false);

        const string addSeller = "the seller's VAT number (cac:AccountingSupplierParty/cac:Party/cac:PartyTaxScheme/cbc:CompanyID)";
        const string addBuyer = "the buyer's VAT number (cac:AccountingCustomerParty/cac:Party/cac:PartyTaxScheme/cbc:CompanyID)";

        var missing = new List<string>();
        switch (c.Ids)
        {
            case IdRule.NoVatNumbers:
                return When(sellerVat || buyerVat, () => new(used,
                    $"{what} is {c.Name} ({c.Code}), but the invoice shows a VAT number of the {(sellerVat ? "seller or its tax representative" : "buyer")}.",
                    "Remove the VAT numbers. If VAT does apply, use another category, for example E for exempt."));
            case IdRule.Seller or IdRule.SellerAndBuyer when !sellerAny:
                missing.Add(addSeller + " or national tax number");
                break;
            case IdRule.SellerVat or IdRule.SellerVatAndBuyerVat when !sellerVat:
                missing.Add(addSeller);
                break;
        }

        if (c.Ids == IdRule.SellerAndBuyer && !buyerAny)
            missing.Add(addBuyer + " or company registration number");
        if (c.Ids == IdRule.SellerVatAndBuyerVat && !buyerVat)
            missing.Add(addBuyer);

        return When(missing.Count > 0, () => new(used,
            $"{what} is {c.Name} ({c.Code}), which requires a tax registration number that is missing.",
            $"Add {string.Join(" and ", missing)}."));
    }

    private static IEnumerable<Problem> Rates(Category c, IEnumerable<XElement> categories)
    {
        foreach (var e in categories.Where(e => VatSums.CategoryOf(e) == c.Code))
        {
            var rate = e.NumberAt("cbc:Percent");
            if (e.Has("cbc:Percent") && rate is null)
                continue; // EIV-NUM reports the unreadable number.

            var isWrong = c.Rate switch
            {
                RateRule.AboveZero => rate is null or <= 0,
                RateRule.Zero => rate is not 0,
                _ => e.At("cbc:Percent") is not null,
            };
            if (isWrong)
            {
                yield return new(e.At("cbc:Percent") ?? e,
                    $"The VAT category is {c.Name} ({c.Code}), which needs {RateText(c)}, but {(rate is null ? "the rate is missing" : $"the rate is {Text.Percent(rate.Value)}")}.",
                    c.Rate switch
                    {
                        RateRule.AboveZero => "Enter the VAT rate in cbc:Percent. If no VAT applies, use another category such as Z (zero rated) or E (exempt).",
                        RateRule.Zero => "Set cbc:Percent to 0. If VAT is charged, use category S.",
                        _ => "Remove cbc:Percent completely. Not even 0 is allowed here.",
                    });
            }
        }
    }

    private static IEnumerable<Problem> TaxableAmounts(UblDocument d, Category c)
    {
        foreach (var category in Rows(d, c.Code))
        {
            var row = category.Parent!;
            decimal? rate = null;
            if (c.Rate == RateRule.AboveZero)
            {
                // The standard rate is checked per rate, for example 22% and 9.5% separately.
                rate = category.NumberAt("cbc:Percent");
                if (rate is null)
                    continue;
            }

            var sum = d.VatSums.For(c.Code, rate);
            if (row.NumberAt("cbc:TaxableAmount") is not { } taxable || !sum.IsComplete)
                continue;

            var scope = $"category {c.Code}{(rate is { } r ? $" at {Text.Percent(r)}" : "")}";
            // The official artefacts tolerate a difference below 1.00 for the standard rate only.
            var isWrong = c.Rate == RateRule.AboveZero ? sum.Items == 0 || Math.Abs(taxable - sum.Net) >= 1 : taxable != sum.Net;
            if (isWrong)
            {
                yield return new(row.At("cbc:TaxableAmount")!,
                    sum.Items == 0
                        ? $"The VAT breakdown has a taxable amount of {Text.Amount(taxable)} for {scope}, but no line, allowance or charge uses it."
                        : $"The taxable amount for {scope} is {Text.Amount(taxable)}, but the matching lines plus charges minus allowances add up to {Text.Amount(sum.Net)}. Difference: {Text.Amount(taxable - sum.Net)}.",
                    "Check the VAT category and rate on every line, document allowance and document charge, then recalculate the taxable amount.");
            }
        }
    }

    private static IEnumerable<Problem> VatAmounts(UblDocument d, Category c)
    {
        if (c.Rate == RateRule.AboveZero)
        {
            var rows = Rows(d, c.Code).Select(e => e.Parent!).ToHashSet();
            return VatBreakdownRules.VatAmountProblems(d).Where(p => rows.Contains(p.At.Parent!));
        }

        return
            from category in Rows(d, c.Code)
            let vat = category.Parent!.NumberAt("cbc:TaxAmount")
            where vat is not null and not 0
            select new Problem(category.Parent!.At("cbc:TaxAmount")!,
                $"The VAT amount is {Text.Amount(vat.Value)}, but nothing can be charged for {c.Name} ({c.Code}).",
                "Set the VAT amount to 0.00. If VAT is charged, use category S.");
    }

    private static IEnumerable<Problem> Reasons(UblDocument d, Category c) =>
        from category in Rows(d, c.Code)
        let given = category.At("cbc:TaxExemptionReason") ?? category.At("cbc:TaxExemptionReasonCode")
        let hasReason = category.Has("cbc:TaxExemptionReason") || category.Has("cbc:TaxExemptionReasonCode")
        where c.NeedsReason ? !hasReason : given is not null
        select c.NeedsReason
            ? new Problem(category, $"No VAT is charged because the supply is {c.Name} ({c.Code}), but no reason is given.",
                "Add cbc:TaxExemptionReason with the legal reason as text, or cbc:TaxExemptionReasonCode with a VATEX code.")
            : new Problem(given!, $"An exemption reason is given, but {c.Name} ({c.Code}) is not an exemption.",
                "Remove the exemption reason. If the supply is exempt, use category E.");

    private static string RateText(Category c) => c.Rate switch
    {
        RateRule.AboveZero => "a rate above 0%",
        RateRule.Zero => "a rate of 0%",
        _ => "no rate at all",
    };

    /// <summary>Tax category elements of the breakdown rows with the given code.</summary>
    private static IEnumerable<XElement> Rows(UblDocument d, string code) =>
        d.VatBreakdown.Select(r => r.At("cac:TaxCategory")).OfType<XElement>().Where(e => VatSums.CategoryOf(e) == code);

    private static IEnumerable<XElement> LineCategories(UblDocument d) => CategoriesOf(d.Lines, "cac:Item/cac:ClassifiedTaxCategory");

    private static IEnumerable<XElement> CategoriesOf(IEnumerable<XElement> items, string path = "cac:TaxCategory") => items.SelectMany(e => e.All(path));
}
