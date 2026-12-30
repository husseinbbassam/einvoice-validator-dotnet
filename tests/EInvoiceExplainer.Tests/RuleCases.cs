using System.Xml.Linq;

namespace EInvoiceExplainer.Tests;

/// <summary>
/// One broken invoice per rule, at least. Each case changes a valid invoice as little as possible and lists every
/// rule that must fire, so a rule that fires too often fails the test too. The same cases are used by
/// tools/CompareWithOfficial to check that the official artefacts agree.
/// </summary>
internal static class RuleCases
{
    /// <param name="RuleId">Rule under test.</param>
    /// <param name="Name">What was broken.</param>
    /// <param name="Invoice">The broken invoice.</param>
    /// <param name="AlsoFires">Other rules that the same mistake breaks.</param>
    public sealed record Case(string RuleId, string Name, Func<XDocument> Invoice, string[] AlsoFires);

    private const string Seller = "cac:AccountingSupplierParty/cac:Party";
    private const string Buyer = "cac:AccountingCustomerParty/cac:Party";
    private const string Totals = "cac:LegalMonetaryTotal";
    private const string Allowance = "cac:AllowanceCharge[cbc:ChargeIndicator='false']";
    private const string Charge = "cac:AllowanceCharge[cbc:ChargeIndicator='true']";
    private const string Line1 = "cac:InvoiceLine[1]";
    private const string Row1 = "cac:TaxTotal[1]/cac:TaxSubtotal[1]";
    private const string Row2 = "cac:TaxTotal[1]/cac:TaxSubtotal[2]";
    private const string LineVat = "cac:InvoiceLine/cac:Item/cac:ClassifiedTaxCategory";

    public static IReadOnlyList<Case> All { get; } =
    [
        // Reading
        Full("EIV-NUM", "comma as decimal separator", d => d.Set($"{Totals}/cbc:PayableAmount", "1000,00")),
        Full("EIV-NUM", "exponent", d => d.Set($"{Line1}/cbc:InvoicedQuantity", "1e1")),
        Full("EIV-NUM", "too many digits for decimal", d => d.Set($"{Line1}/cbc:InvoicedQuantity", "0.12345678901234567890123456789")),
        Full("EIV-NUM", "absurd percentage", d => d.Set($"{Line1}/cac:Item/cac:ClassifiedTaxCategory/cbc:Percent", "1000000")),
        Full("EIV-DATE", "local date format", d => d.Set("cbc:IssueDate", "31.3.2026")),
        Full("EIV-DATE", "impossible date", d => d.Set("cbc:IssueDate", "2026-02-30")),
        Full("EIV-IND", "no charge indicator", d => d.Remove($"{Line1}/{Charge}/cbc:ChargeIndicator")),

        // Document
        Full("BR-01", "missing", d => d.Remove("cbc:CustomizationID")),
        Full("BR-02", "missing", d => d.Remove("cbc:ID")),
        Full("BR-02", "empty", d => d.Set("cbc:ID", "  ")),
        Full("BR-03", "missing", d => d.Remove("cbc:IssueDate")),
        Full("BR-04", "missing", d => d.Remove("cbc:InvoiceTypeCode")),
        Full("BR-05", "missing", d => d.Remove("cbc:DocumentCurrencyCode")),
        Full("BR-16", "no lines", d => d.Remove("cac:InvoiceLine"), "BR-CO-10", "BR-S-08"),
        Full("BR-53", "no VAT total in accounting currency", d => d.Remove("cac:TaxTotal[2]")),
        Full("BR-CO-03", "date and code", d => d.AddXml(".", "<cbc:TaxPointDate>2026-03-31</cbc:TaxPointDate>").AddXml("cac:InvoicePeriod", "<cbc:DescriptionCode>35</cbc:DescriptionCode>")),
        Full("BR-29", "end before start", d => d.Set("cac:InvoicePeriod/cbc:EndDate", "2026-02-28")),
        Full("BR-CO-19", "empty period", d => d.Remove("cac:InvoicePeriod/*")),

        // Parties
        Full("BR-06", "missing", d => d.Remove($"{Seller}/cac:PartyLegalEntity/cbc:RegistrationName")),
        Full("BR-07", "missing", d => d.Remove($"{Buyer}/cac:PartyLegalEntity/cbc:RegistrationName")),
        Full("BR-08", "missing", d => d.Remove($"{Seller}/cac:PostalAddress")),
        Full("BR-09", "missing", d => d.Remove($"{Seller}/cac:PostalAddress/cac:Country")),
        Full("BR-10", "missing", d => d.Remove($"{Buyer}/cac:PostalAddress")),
        Full("BR-11", "missing", d => d.Remove($"{Buyer}/cac:PostalAddress/cac:Country")),
        Full("BR-17", "no name", d => d.Remove("cac:PayeeParty/cac:PartyName")),
        Full("BR-17", "same as seller", d => d.Set("cac:PayeeParty/cac:PartyName/cbc:Name", "Example Seller")),
        Full("BR-18", "missing", d => d.Remove("cac:TaxRepresentativeParty/cac:PartyName")),
        Full("BR-19", "missing", d => d.Remove("cac:TaxRepresentativeParty/cac:PostalAddress")),
        Full("BR-20", "missing", d => d.Remove("cac:TaxRepresentativeParty/cac:PostalAddress/cac:Country")),
        Full("BR-56", "missing", d => d.Remove("cac:TaxRepresentativeParty/cac:PartyTaxScheme")),
        Full("BR-57", "missing", d => d.Remove("cac:Delivery/cac:DeliveryLocation/cac:Address/cac:Country")),
        Full("BR-62", "missing", d => d.SetAttribute($"{Seller}/cbc:EndpointID", "schemeID", null)),
        Full("BR-63", "missing", d => d.SetAttribute($"{Buyer}/cbc:EndpointID", "schemeID", null)),
        Full("BR-CO-26", "no identifier", d => d.Remove($"{Seller}/cac:PartyTaxScheme")),
        Full("BR-CO-26", "only a SEPA creditor ID", d => d.Remove($"{Seller}/cac:PartyTaxScheme").AddXml(Seller, "<cac:PartyIdentification><cbc:ID schemeID=\"SEPA\">SI12ZZZ</cbc:ID></cac:PartyIdentification>")),
        Full("BR-CO-09", "no prefix", d => d.Set($"{Seller}/cac:PartyTaxScheme/cbc:CompanyID", "12345678")),

        // Lines
        Full("BR-21", "missing", d => d.Remove($"{Line1}/cbc:ID")),
        Full("BR-22", "missing", d => d.Remove($"{Line1}/cbc:InvoicedQuantity"), "BR-23"),
        Full("BR-23", "missing", d => d.SetAttribute($"{Line1}/cbc:InvoicedQuantity", "unitCode", null)),
        Full("BR-24", "missing", d => d.Remove($"{Line1}/cbc:LineExtensionAmount")),
        Full("BR-25", "missing", d => d.Remove($"{Line1}/cac:Item/cbc:Name")),
        Full("BR-26", "missing", d => d.Remove($"{Line1}/cac:Price/cbc:PriceAmount")),
        Full("BR-27", "negative", d => d.Set($"{Line1}/cac:Price/cbc:PriceAmount", "-100.00")),
        Full("BR-28", "negative", d => d.Set($"{Line1}/cac:Price/cac:AllowanceCharge/cbc:BaseAmount", "-105.00")),
        Full("BR-30", "end before start", d => d.Set($"{Line1}/cac:InvoicePeriod/cbc:EndDate", "2026-02-28")),
        Full("BR-CO-20", "empty period", d => d.Remove($"{Line1}/cac:InvoicePeriod/*")),
        Full("BR-54", "no value", d => d.Remove($"{Line1}/cac:Item/cac:AdditionalItemProperty/cbc:Value")),
        Full("BR-54", "no name", d => d.Remove($"{Line1}/cac:Item/cac:AdditionalItemProperty/cbc:Name")),
        Full("BR-64", "missing", d => d.SetAttribute($"{Line1}/cac:Item/cac:StandardItemIdentification/cbc:ID", "schemeID", null)),
        Full("BR-65", "missing", d => d.SetAttribute($"{Line1}/cac:Item/cac:CommodityClassification/cbc:ItemClassificationCode", "listID", null)),

        // Allowances and charges
        Full("BR-31", "missing", d => d.Remove($"{Allowance}/cbc:Amount")),
        Full("BR-32", "missing", d => d.Remove($"{Allowance}/cac:TaxCategory"), "BR-S-08"),
        Full("BR-32", "tax scheme missing", d => d.Remove($"{Allowance}/cac:TaxCategory/cac:TaxScheme")),
        Full("BR-33", "missing", d => d.Remove($"{Allowance}/cbc:AllowanceChargeReasonCode"), "BR-CO-21"),
        Full("BR-CO-21", "missing", d => d.Remove($"{Allowance}/cbc:AllowanceChargeReasonCode"), "BR-33"),
        Full("BR-36", "missing", d => d.Remove($"{Charge}/cbc:Amount")),
        Full("BR-37", "missing", d => d.Remove($"{Charge}/cac:TaxCategory"), "BR-S-08"),
        Full("BR-38", "missing", d => d.Remove($"{Charge}/cbc:AllowanceChargeReasonCode"), "BR-CO-22"),
        Full("BR-CO-22", "missing", d => d.Remove($"{Charge}/cbc:AllowanceChargeReasonCode"), "BR-38"),
        Full("BR-41", "missing", d => d.Remove($"{Line1}/{Allowance}/cbc:Amount")),
        Full("BR-42", "missing", d => d.Remove($"{Line1}/{Allowance}/cbc:AllowanceChargeReason"), "BR-CO-23"),
        Full("BR-CO-23", "missing", d => d.Remove($"{Line1}/{Allowance}/cbc:AllowanceChargeReason"), "BR-42"),
        Full("BR-43", "missing", d => d.Remove($"{Line1}/{Charge}/cbc:Amount")),
        Full("BR-44", "missing", d => d.Remove($"{Line1}/{Charge}/cbc:AllowanceChargeReason"), "BR-CO-24"),
        Full("BR-CO-24", "missing", d => d.Remove($"{Line1}/{Charge}/cbc:AllowanceChargeReason"), "BR-44"),

        // Payment and references
        Full("BR-49", "missing", d => d.Remove("cac:PaymentMeans[2]/cbc:PaymentMeansCode")),
        Full("BR-50", "empty account number", d => d.Set("cac:PaymentMeans[1]/cac:PayeeFinancialAccount/cbc:ID", "")),
        Full("BR-51", "full card number", d => d.Set("cac:PaymentMeans[2]/cac:CardAccount/cbc:PrimaryAccountNumberID", "4111111111111111")),
        Full("BR-52", "missing", d => d.Remove("cac:AdditionalDocumentReference/cbc:ID")),
        Full("BR-55", "missing", d => d.Remove("cac:BillingReference/cac:InvoiceDocumentReference/cbc:ID")),
        Full("BR-61", "no account", d => d.Remove("cac:PaymentMeans[1]/cac:PayeeFinancialAccount")),

        // Totals
        Full("BR-12", "missing", d => d.Remove($"{Totals}/cbc:LineExtensionAmount")),
        Full("BR-13", "missing", d => d.Remove($"{Totals}/cbc:TaxExclusiveAmount")),
        Full("BR-14", "missing", d => d.Remove($"{Totals}/cbc:TaxInclusiveAmount")),
        Full("BR-15", "missing", d => d.Remove($"{Totals}/cbc:PayableAmount")),
        Full("BR-CO-10", "one cent off", d => d.Set($"{Totals}/cbc:LineExtensionAmount", "1060.51"), "BR-CO-13"),
        Full("BR-CO-11", "one cent off", d => d.Set($"{Totals}/cbc:AllowanceTotalAmount", "60.51"), "BR-CO-13"),
        Full("BR-CO-11", "missing", d => d.Remove($"{Totals}/cbc:AllowanceTotalAmount"), "BR-CO-13"),
        Full("BR-CO-12", "one cent off", d => d.Set($"{Totals}/cbc:ChargeTotalAmount", "19.99"), "BR-CO-13"),
        Full("BR-CO-12", "missing", d => d.Remove($"{Totals}/cbc:ChargeTotalAmount"), "BR-CO-13"),
        Full("BR-CO-13", "one cent off", d => d.Set($"{Totals}/cbc:TaxExclusiveAmount", "1020.01"), "BR-CO-15"),
        Full("BR-CO-14", "one cent off", d => d.Set("cac:TaxTotal[1]/cbc:TaxAmount", "211.85"), "BR-CO-15"),
        Full("BR-CO-15", "one cent off", d => d.Set($"{Totals}/cbc:TaxInclusiveAmount", "1231.85"), "BR-CO-16"),
        Full("BR-CO-15", "no VAT total in invoice currency", d => d.SetAttribute("cac:TaxTotal[1]/cbc:TaxAmount", "currencyID", "SEK")),
        Full("BR-CO-16", "one cent off", d => d.Set($"{Totals}/cbc:PayableAmount", "1000.01")),
        Full("BR-CO-16", "prepayment ignored", d => d.Remove($"{Totals}/cbc:PrepaidAmount")),

        // Decimals. A trailing zero keeps the value the same, so only the decimals rule may fire.
        Decimals("BR-DEC-01", $"{Allowance}/cbc:Amount", "60.500"),
        Decimals("BR-DEC-02", $"{Allowance}/cbc:BaseAmount", "1210.000"),
        Decimals("BR-DEC-05", $"{Charge}/cbc:Amount", "20.000"),
        Decimals("BR-DEC-06", $"{Charge}/cbc:BaseAmount", "1000.000"),
        Decimals("BR-DEC-09", $"{Totals}/cbc:LineExtensionAmount", "1060.500"),
        Decimals("BR-DEC-10", $"{Totals}/cbc:AllowanceTotalAmount", "60.500"),
        Decimals("BR-DEC-11", $"{Totals}/cbc:ChargeTotalAmount", "20.000"),
        Decimals("BR-DEC-12", $"{Totals}/cbc:TaxExclusiveAmount", "1020.000"),
        Decimals("BR-DEC-13", "cac:TaxTotal[1]/cbc:TaxAmount", "211.840"),
        Decimals("BR-DEC-14", $"{Totals}/cbc:TaxInclusiveAmount", "1231.840"),
        Decimals("BR-DEC-15", "cac:TaxTotal[2]/cbc:TaxAmount", "2400.150"),
        Decimals("BR-DEC-16", $"{Totals}/cbc:PrepaidAmount", "231.800"),
        Decimals("BR-DEC-17", $"{Totals}/cbc:PayableRoundingAmount", "-0.040"),
        Decimals("BR-DEC-18", $"{Totals}/cbc:PayableAmount", "1000.000"),
        Decimals("BR-DEC-19", $"{Row1}/cbc:TaxableAmount", "919.500"),
        Decimals("BR-DEC-20", $"{Row1}/cbc:TaxAmount", "202.290"),
        Decimals("BR-DEC-23", $"{Line1}/cbc:LineExtensionAmount", "960.000"),
        Decimals("BR-DEC-24", $"{Line1}/{Allowance}/cbc:Amount", "50.000"),
        Decimals("BR-DEC-25", $"{Line1}/{Allowance}/cbc:BaseAmount", "1000.000"),
        Decimals("BR-DEC-27", $"{Line1}/{Charge}/cbc:Amount", "10.000"),
        Decimals("BR-DEC-28", $"{Line1}/{Charge}/cbc:BaseAmount", "1000.000"),

        // VAT breakdown
        Full("BR-CO-04", "missing", d => d.Remove("cac:InvoiceLine[2]/cac:Item/cac:ClassifiedTaxCategory"), "BR-S-08"),
        Full("BR-CO-18", "missing", d => d.Remove("cac:TaxTotal[1]/cac:TaxSubtotal"), "BR-S-01"),
        Full("BR-45", "missing", d => d.Remove($"{Row1}/cbc:TaxableAmount")),
        Full("BR-46", "missing", d => d.Remove($"{Row1}/cbc:TaxAmount")),
        Full("BR-47", "missing", d => d.Remove($"{Row2}/cac:TaxCategory/cbc:ID")),
        Full("BR-48", "missing", d => d.Remove($"{Row2}/cac:TaxCategory/cbc:Percent")),
        Full("BR-CO-17", "one euro off", d => d.Set($"{Row1}/cbc:TaxAmount", "203.29").Set("cac:TaxTotal[1]/cbc:TaxAmount", "212.84"), "BR-CO-15", "BR-S-09"),

        // VAT categories
        Full("BR-S-01", "used but not in breakdown", d => d.Set("cac:TaxTotal[1]/cac:TaxSubtotal/cac:TaxCategory/cbc:ID", "L")),
        Full("BR-S-02", "no seller tax number", d => WithoutSellerTaxNumbers(d).Remove("cac:AllowanceCharge/cac:TaxCategory"), "BR-32", "BR-37", "BR-56", "BR-CO-26", "BR-S-08"),
        Full("BR-S-03", "no seller tax number", d => WithoutSellerTaxNumbers(d), "BR-56", "BR-CO-26", "BR-S-02", "BR-S-04"),
        Full("BR-S-04", "no seller tax number", d => WithoutSellerTaxNumbers(d), "BR-56", "BR-CO-26", "BR-S-02", "BR-S-03"),
        Full("BR-S-05", "zero rate", d => d.Set($"{Line1}/cac:Item/cac:ClassifiedTaxCategory/cbc:Percent", "0"), "BR-S-08"),
        Full("BR-S-06", "zero rate", d => d.Set($"{Allowance}/cac:TaxCategory/cbc:Percent", "0"), "BR-S-08"),
        Full("BR-S-07", "no rate", d => d.Remove($"{Charge}/cac:TaxCategory/cbc:Percent"), "BR-S-08"),
        Full("BR-S-08", "wrong taxable amount", d => d.Set($"{Row2}/cbc:TaxableAmount", "102.50")),
        Full("BR-S-08", "rate not used on any line", d => d.Set($"{Row2}/cac:TaxCategory/cbc:Percent", "10")),
        Full("BR-S-09", "one euro off", d => d.Set($"{Row1}/cbc:TaxAmount", "201.29").Set("cac:TaxTotal[1]/cbc:TaxAmount", "210.84"), "BR-CO-15", "BR-CO-17"),
        Full("BR-S-10", "exemption reason given", d => d.AddXml($"{Row1}/cac:TaxCategory", "<cbc:TaxExemptionReason>None</cbc:TaxExemptionReason>")),

        .. ZeroRateCases("Z", "BR-Z"),
        .. ZeroRateCases("E", "BR-E"),
        .. ZeroRateCases("AE", "BR-AE"),
        .. ZeroRateCases("K", "BR-IC"),
        .. ZeroRateCases("G", "BR-G"),
        .. ZeroRateCases("O", "BR-O"),

        WithoutVat("BR-AE-02", "AE", "no buyer registration", d => d.Remove($"{Buyer}/cac:PartyTaxScheme"), "BR-AE-03", "BR-AE-04"),
        WithoutVat("BR-IC-02", "K", "no buyer VAT number", d => d.Remove($"{Buyer}/cac:PartyTaxScheme"), "BR-IC-03", "BR-IC-04"),
        WithoutVat("BR-IC-11", "K", "no delivery date", d => d.Remove("cac:Delivery/cbc:ActualDeliveryDate")),
        WithoutVat("BR-IC-12", "K", "no delivery country", d => d.Remove("cac:Delivery/cac:DeliveryLocation")),
        WithoutVat("BR-O-11", "O", "another category in breakdown", d => d.AddXml("cac:TaxTotal",
            "<cac:TaxSubtotal><cbc:TaxableAmount currencyID=\"EUR\">0.00</cbc:TaxableAmount><cbc:TaxAmount currencyID=\"EUR\">0.00</cbc:TaxAmount><cac:TaxCategory><cbc:ID>L</cbc:ID><cbc:Percent>0</cbc:Percent><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:TaxCategory></cac:TaxSubtotal>")),
        WithoutVat("BR-O-12", "O", "another category on a line", d => d.Set($"{LineVat}/cbc:ID", "L"), "BR-O-08"),
        WithoutVat("BR-O-13", "O", "another category on an allowance", d => d.Set($"{Allowance}/cac:TaxCategory/cbc:ID", "L"), "BR-O-08"),
        WithoutVat("BR-O-14", "O", "another category on a charge", d => d.Set($"{Charge}/cac:TaxCategory/cbc:ID", "L"), "BR-O-08"),

        // Code lists
        Full("BR-CL-01", "unknown type", d => d.Set("cbc:InvoiceTypeCode", "999")),
        Full("BR-CL-03", "unknown currency", d => d.SetAttribute($"{Line1}/cac:Price/cbc:PriceAmount", "currencyID", "EURO")),
        Full("BR-CL-03", "no currency", d => d.SetAttribute($"{Line1}/cac:Price/cbc:PriceAmount", "currencyID", null)),
        Full("BR-CL-04", "lower case", d => d.Set("cbc:DocumentCurrencyCode", "eur"), "BR-CO-15"),
        Full("BR-CL-05", "unknown currency", d => d.Set("cbc:TaxCurrencyCode", "SKR"), "BR-53"),
        Full("BR-CL-06", "unknown code", d => d.AddXml("cac:InvoicePeriod", "<cbc:DescriptionCode>99</cbc:DescriptionCode>")),
        Full("BR-CL-14", "UK instead of GB", d => d.Set($"{Buyer}/cac:PostalAddress/cac:Country/cbc:IdentificationCode", "UK")),
        Full("BR-CL-15", "unknown country", d => d.Set($"{Line1}/cac:Item/cac:OriginCountry/cbc:IdentificationCode", "QQ")),
        Full("BR-CL-16", "unknown code", d => d.Set("cac:PaymentMeans[2]/cbc:PaymentMeansCode", "79")),
        Full("BR-CL-17", "unknown category", d => d.Set($"{Row2}/cac:TaxCategory/cbc:ID", "X")),
        Full("BR-CL-18", "unknown category", d => d.Set($"{Line1}/cac:Item/cac:ClassifiedTaxCategory/cbc:ID", "X"), "BR-S-08"),
        Full("BR-CL-19", "charge code on an allowance", d => d.Set($"{Allowance}/cbc:AllowanceChargeReasonCode", "FC")),
        Full("BR-CL-20", "allowance code on a charge", d => d.Set($"{Charge}/cbc:AllowanceChargeReasonCode", "95")),
    ];

    /// <summary>Breaks each of the ten category rules for a category in which no VAT is charged.</summary>
    private static IEnumerable<Case> ZeroRateCases(string category, string prefix)
    {
        Case Break(string number, string name, Func<XDocument, XDocument> change, params string[] also) =>
            WithoutVat($"{prefix}-{number}", category, name, change, also);

        yield return Break("01", "used but not in breakdown", d => d.Set($"{Row1}/cac:TaxCategory/cbc:ID", "L"),
            category == "O" ? ["BR-48"] : []);
        yield return Break("01", "two breakdown rows", d =>
        {
            var row = d.Root!.Descendants().First(e => e.Name.LocalName == "TaxSubtotal");
            row.AddAfterSelf(new XElement(row));
            return d;
        });

        if (category == "O")
        {
            Func<XDocument, XDocument> addVatNumber = d => d.AddXml(Seller,
                "<cac:PartyTaxScheme><cbc:CompanyID>SI12345678</cbc:CompanyID><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:PartyTaxScheme>");
            foreach (var number in new[] { "02", "03", "04" })
                yield return Break(number, "seller VAT number given", addVatNumber, Others(number));

            Func<string, Func<XDocument, XDocument>> addRate = path => d => d.AddXml(path, "<cbc:Percent>0</cbc:Percent>");
            yield return Break("05", "rate given", addRate(LineVat));
            yield return Break("06", "rate given", addRate($"{Allowance}/cac:TaxCategory"));
            yield return Break("07", "rate given", addRate($"{Charge}/cac:TaxCategory"));
        }
        else
        {
            foreach (var number in new[] { "02", "03", "04" })
                yield return Break(number, "no seller tax number", d => d.Remove($"{Seller}/cac:PartyTaxScheme"), Others(number));

            yield return Break("05", "rate above zero", d => d.Set($"{LineVat}/cbc:Percent", "22"));
            yield return Break("06", "rate above zero", d => d.Set($"{Allowance}/cac:TaxCategory/cbc:Percent", "22"));
            yield return Break("07", "rate missing", d => d.Remove($"{Charge}/cac:TaxCategory/cbc:Percent"));
        }

        yield return Break("08", "one cent off", d => d.Set($"{Row1}/cbc:TaxableAmount", "95.01"));
        yield return Break("09", "VAT charged", d => d.Set($"{Row1}/cbc:TaxAmount", "0.40"), "BR-CO-14");
        yield return category == "Z"
            ? Break("10", "exemption reason given", d => d.AddXml($"{Row1}/cac:TaxCategory", "<cbc:TaxExemptionReasonCode>VATEX-EU-O</cbc:TaxExemptionReasonCode>"))
            : Break("10", "no exemption reason", d => d.Remove($"{Row1}/cac:TaxCategory/cbc:TaxExemptionReason"));

        string[] Others(string number) => [.. new[] { "02", "03", "04" }.Where(n => n != number).Select(n => $"{prefix}-{n}")];
    }

    private static XDocument WithoutSellerTaxNumbers(XDocument d) =>
        d.Remove($"{Seller}/cac:PartyTaxScheme").Remove("cac:TaxRepresentativeParty/cac:PartyTaxScheme");

    private static Case Full(string ruleId, string name, Func<XDocument, XDocument> change, params string[] also) =>
        new(ruleId, name, () => change(TestInvoices.Full()), also);

    private static Case Decimals(string ruleId, string path, string value) => Full(ruleId, "three decimals", d => d.Set(path, value));

    private static Case WithoutVat(string ruleId, string category, string name, Func<XDocument, XDocument> change, params string[] also) =>
        new(ruleId, name, () => change(TestInvoices.WithoutVat(category)), also);
}
