namespace EInvoiceExplainer.Rules;

/// <summary>All rules, in the order they are listed.</summary>
internal static class RuleCatalog
{
    public static IReadOnlyList<Rule> All { get; } =
    [
        .. ReadingRules.All,
        .. DocumentRules.All,
        .. PartyRules.All,
        .. LineRules.All,
        .. AllowanceChargeRules.All,
        .. PaymentAndReferenceRules.All,
        .. TotalsRules.All,
        .. DecimalRules.All,
        .. VatBreakdownRules.All,
        .. VatCategoryRules.All,
        .. CodeListRules.All,
    ];
}
