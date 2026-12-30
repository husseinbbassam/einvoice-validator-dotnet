using EInvoiceExplainer.Xml;

namespace EInvoiceExplainer.Rules;

/// <summary>Payment instructions and references to other documents.</summary>
internal static class PaymentAndReferenceRules
{
    public static IReadOnlyList<Rule> All { get; } =
    [
        new("BR-49", RuleGroup.MandatoryFields, "Payment instructions (BG-16) say how to pay (BT-81)", d =>
            from e in d.Root.All("cac:PaymentMeans")
            where !e.Has("cbc:PaymentMeansCode")
            select new Problem(e, "The payment instructions do not say how to pay.", "Add cbc:PaymentMeansCode, for example 58 (SEPA credit transfer) or 30 (credit transfer).")),

        new("BR-50", RuleGroup.MandatoryFields, "A credit transfer account (BG-17) has an account number (BT-84)", d =>
            from e in d.Root.All("cac:PaymentMeans").Where(e => IsCreditTransfer(e.TextAt("cbc:PaymentMeansCode"))).SelectMany(e => e.All("cac:PayeeFinancialAccount"))
            where !e.Has("cbc:ID")
            select new Problem(e, "The bank account for the transfer has no account number.", "Add cbc:ID with the IBAN, or the local account number if there is no IBAN.")),

        new("BR-51", RuleGroup.MandatoryFields, "Only part of a payment card number is shown (BT-87)", d =>
            from e in d.Root.All("cac:PaymentMeans/cac:CardAccount/cbc:PrimaryAccountNumberID")
            where e.Value.Trim().Length > 10
            // The number itself is left out of the message on purpose: reports end up in logs.
            select new Problem(e, "The payment card number looks complete. Card security rules allow only the first 6 and last 4 digits on an invoice.",
                "Keep only the last 4 to 6 digits, and treat this file as sensitive."),
            Severity.Warning),

        new("BR-52", RuleGroup.MandatoryFields, "Each supporting document (BG-24) has a reference (BT-122)", d =>
            from e in d.Root.All("cac:AdditionalDocumentReference")
            where !e.Has("cbc:ID")
            select new Problem(e, "A supporting document is listed without a reference.", "Add cbc:ID with the document number or file name.")),

        new("BR-55", RuleGroup.MandatoryFields, "Each reference to an earlier invoice (BG-3) has its number (BT-25)", d =>
            from e in d.Root.All("cac:BillingReference")
            where !e.Has("cac:InvoiceDocumentReference/cbc:ID")
            select new Problem(e, "An earlier invoice is referenced without its number.", "Add cac:InvoiceDocumentReference/cbc:ID with the number of the earlier invoice.")),

        new("BR-61", RuleGroup.MandatoryFields, "Payment by credit transfer names the account to pay to (BT-84)", d =>
            from e in d.Root.All("cac:PaymentMeans")
            let code = e.TextAt("cbc:PaymentMeansCode")
            where IsCreditTransfer(code) && e.At("cac:PayeeFinancialAccount/cbc:ID") is null
            select new Problem(e, $"Payment means {code} is a credit transfer, but no account is given.", "Add cac:PayeeFinancialAccount/cbc:ID with the IBAN.")),
    ];

    private static bool IsCreditTransfer(string paymentMeansCode) => paymentMeansCode is "30" or "58";
}
