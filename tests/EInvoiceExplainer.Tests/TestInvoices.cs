using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;

namespace EInvoiceExplainer.Tests;

/// <summary>Valid invoices written for this project, and helpers to break them in one place at a time.</summary>
internal static class TestInvoices
{
    private const string InvoiceNamespace = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
    private const string CreditNoteNamespace = "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2";
    private const string Declarations =
        "xmlns=\"" + InvoiceNamespace + "\" " +
        "xmlns:cac=\"urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2\" " +
        "xmlns:cbc=\"urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2\"";

    private static readonly XmlNamespaceManager Namespaces = CreateNamespaces();

    /// <summary>Uses nearly every element the rules look at: two VAT rates, allowances, charges, prepayment and rounding.</summary>
    public static XDocument Full() => XDocument.Parse($"""
        <Invoice {Declarations}>
          <cbc:CustomizationID>urn:cen.eu:en16931:2017</cbc:CustomizationID>
          <cbc:ID>2026-0042</cbc:ID>
          <cbc:IssueDate>2026-03-31</cbc:IssueDate>
          <cbc:DueDate>2026-04-30</cbc:DueDate>
          <cbc:InvoiceTypeCode>380</cbc:InvoiceTypeCode>
          <cbc:DocumentCurrencyCode>EUR</cbc:DocumentCurrencyCode>
          <cbc:TaxCurrencyCode>SEK</cbc:TaxCurrencyCode>
          <cac:InvoicePeriod><cbc:StartDate>2026-03-01</cbc:StartDate><cbc:EndDate>2026-03-31</cbc:EndDate></cac:InvoicePeriod>
          <cac:BillingReference><cac:InvoiceDocumentReference><cbc:ID>2026-0001</cbc:ID></cac:InvoiceDocumentReference></cac:BillingReference>
          <cac:AdditionalDocumentReference><cbc:ID>timesheet.pdf</cbc:ID></cac:AdditionalDocumentReference>
          <cac:AccountingSupplierParty><cac:Party>
            <cbc:EndpointID schemeID="0088">1234567890128</cbc:EndpointID>
            <cac:PartyName><cbc:Name>Example Seller</cbc:Name></cac:PartyName>
            <cac:PostalAddress><cbc:CityName>Ljubljana</cbc:CityName><cac:Country><cbc:IdentificationCode>SI</cbc:IdentificationCode></cac:Country></cac:PostalAddress>
            <cac:PartyTaxScheme><cbc:CompanyID>SI12345678</cbc:CompanyID><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:PartyTaxScheme>
            <cac:PartyLegalEntity><cbc:RegistrationName>Example Seller d.o.o.</cbc:RegistrationName></cac:PartyLegalEntity>
          </cac:Party></cac:AccountingSupplierParty>
          <cac:AccountingCustomerParty><cac:Party>
            <cbc:EndpointID schemeID="0088">9876543210982</cbc:EndpointID>
            <cac:PostalAddress><cac:Country><cbc:IdentificationCode>SI</cbc:IdentificationCode></cac:Country></cac:PostalAddress>
            <cac:PartyLegalEntity><cbc:RegistrationName>Example Buyer d.d.</cbc:RegistrationName></cac:PartyLegalEntity>
          </cac:Party></cac:AccountingCustomerParty>
          <cac:PayeeParty><cac:PartyIdentification><cbc:ID>F-77</cbc:ID></cac:PartyIdentification><cac:PartyName><cbc:Name>Example Factoring</cbc:Name></cac:PartyName></cac:PayeeParty>
          <cac:TaxRepresentativeParty>
            <cac:PartyName><cbc:Name>Example Tax Office</cbc:Name></cac:PartyName>
            <cac:PostalAddress><cac:Country><cbc:IdentificationCode>SI</cbc:IdentificationCode></cac:Country></cac:PostalAddress>
            <cac:PartyTaxScheme><cbc:CompanyID>SI87654321</cbc:CompanyID><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:PartyTaxScheme>
          </cac:TaxRepresentativeParty>
          <cac:Delivery>
            <cbc:ActualDeliveryDate>2026-03-30</cbc:ActualDeliveryDate>
            <cac:DeliveryLocation><cac:Address><cac:Country><cbc:IdentificationCode>SI</cbc:IdentificationCode></cac:Country></cac:Address></cac:DeliveryLocation>
          </cac:Delivery>
          <cac:PaymentMeans><cbc:PaymentMeansCode>58</cbc:PaymentMeansCode><cac:PayeeFinancialAccount><cbc:ID>SI56012345678901234</cbc:ID></cac:PayeeFinancialAccount></cac:PaymentMeans>
          <cac:PaymentMeans><cbc:PaymentMeansCode>48</cbc:PaymentMeansCode><cac:CardAccount><cbc:PrimaryAccountNumberID>1234</cbc:PrimaryAccountNumberID><cbc:NetworkID>VISA</cbc:NetworkID></cac:CardAccount></cac:PaymentMeans>
          <cac:AllowanceCharge>
            <cbc:ChargeIndicator>false</cbc:ChargeIndicator><cbc:AllowanceChargeReasonCode>95</cbc:AllowanceChargeReasonCode>
            <cbc:Amount currencyID="EUR">60.50</cbc:Amount><cbc:BaseAmount currencyID="EUR">1210.00</cbc:BaseAmount>
            <cac:TaxCategory><cbc:ID>S</cbc:ID><cbc:Percent>22</cbc:Percent><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:TaxCategory>
          </cac:AllowanceCharge>
          <cac:AllowanceCharge>
            <cbc:ChargeIndicator>true</cbc:ChargeIndicator><cbc:AllowanceChargeReasonCode>FC</cbc:AllowanceChargeReasonCode>
            <cbc:Amount currencyID="EUR">20.00</cbc:Amount><cbc:BaseAmount currencyID="EUR">1000.00</cbc:BaseAmount>
            <cac:TaxCategory><cbc:ID>S</cbc:ID><cbc:Percent>22</cbc:Percent><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:TaxCategory>
          </cac:AllowanceCharge>
          <cac:TaxTotal>
            <cbc:TaxAmount currencyID="EUR">211.84</cbc:TaxAmount>
            <cac:TaxSubtotal>
              <cbc:TaxableAmount currencyID="EUR">919.50</cbc:TaxableAmount><cbc:TaxAmount currencyID="EUR">202.29</cbc:TaxAmount>
              <cac:TaxCategory><cbc:ID>S</cbc:ID><cbc:Percent>22</cbc:Percent><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:TaxCategory>
            </cac:TaxSubtotal>
            <cac:TaxSubtotal>
              <cbc:TaxableAmount currencyID="EUR">100.50</cbc:TaxableAmount><cbc:TaxAmount currencyID="EUR">9.55</cbc:TaxAmount>
              <cac:TaxCategory><cbc:ID>S</cbc:ID><cbc:Percent>9.5</cbc:Percent><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:TaxCategory>
            </cac:TaxSubtotal>
          </cac:TaxTotal>
          <cac:TaxTotal><cbc:TaxAmount currencyID="SEK">2400.15</cbc:TaxAmount></cac:TaxTotal>
          <cac:LegalMonetaryTotal>
            <cbc:LineExtensionAmount currencyID="EUR">1060.50</cbc:LineExtensionAmount>
            <cbc:TaxExclusiveAmount currencyID="EUR">1020.00</cbc:TaxExclusiveAmount>
            <cbc:TaxInclusiveAmount currencyID="EUR">1231.84</cbc:TaxInclusiveAmount>
            <cbc:AllowanceTotalAmount currencyID="EUR">60.50</cbc:AllowanceTotalAmount>
            <cbc:ChargeTotalAmount currencyID="EUR">20.00</cbc:ChargeTotalAmount>
            <cbc:PrepaidAmount currencyID="EUR">231.80</cbc:PrepaidAmount>
            <cbc:PayableRoundingAmount currencyID="EUR">-0.04</cbc:PayableRoundingAmount>
            <cbc:PayableAmount currencyID="EUR">1000.00</cbc:PayableAmount>
          </cac:LegalMonetaryTotal>
          <cac:InvoiceLine>
            <cbc:ID>1</cbc:ID><cbc:InvoicedQuantity unitCode="HUR">10</cbc:InvoicedQuantity><cbc:LineExtensionAmount currencyID="EUR">960.00</cbc:LineExtensionAmount>
            <cac:InvoicePeriod><cbc:StartDate>2026-03-01</cbc:StartDate><cbc:EndDate>2026-03-15</cbc:EndDate></cac:InvoicePeriod>
            <cac:AllowanceCharge><cbc:ChargeIndicator>false</cbc:ChargeIndicator><cbc:AllowanceChargeReason>Loyalty discount</cbc:AllowanceChargeReason><cbc:Amount currencyID="EUR">50.00</cbc:Amount><cbc:BaseAmount currencyID="EUR">1000.00</cbc:BaseAmount></cac:AllowanceCharge>
            <cac:AllowanceCharge><cbc:ChargeIndicator>true</cbc:ChargeIndicator><cbc:AllowanceChargeReason>Travel</cbc:AllowanceChargeReason><cbc:Amount currencyID="EUR">10.00</cbc:Amount><cbc:BaseAmount currencyID="EUR">1000.00</cbc:BaseAmount></cac:AllowanceCharge>
            <cac:Item>
              <cbc:Name>Consulting</cbc:Name>
              <cac:StandardItemIdentification><cbc:ID schemeID="0160">1234567890128</cbc:ID></cac:StandardItemIdentification>
              <cac:OriginCountry><cbc:IdentificationCode>SI</cbc:IdentificationCode></cac:OriginCountry>
              <cac:CommodityClassification><cbc:ItemClassificationCode listID="STI">72000000</cbc:ItemClassificationCode></cac:CommodityClassification>
              <cac:ClassifiedTaxCategory><cbc:ID>S</cbc:ID><cbc:Percent>22</cbc:Percent><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:ClassifiedTaxCategory>
              <cac:AdditionalItemProperty><cbc:Name>Project</cbc:Name><cbc:Value>Migration</cbc:Value></cac:AdditionalItemProperty>
            </cac:Item>
            <cac:Price><cbc:PriceAmount currencyID="EUR">100.00</cbc:PriceAmount><cac:AllowanceCharge><cbc:ChargeIndicator>false</cbc:ChargeIndicator><cbc:Amount currencyID="EUR">5.00</cbc:Amount><cbc:BaseAmount currencyID="EUR">105.00</cbc:BaseAmount></cac:AllowanceCharge></cac:Price>
          </cac:InvoiceLine>
          <cac:InvoiceLine>
            <cbc:ID>2</cbc:ID><cbc:InvoicedQuantity unitCode="C62">4</cbc:InvoicedQuantity><cbc:LineExtensionAmount currencyID="EUR">100.50</cbc:LineExtensionAmount>
            <cac:Item>
              <cbc:Name>Handbook</cbc:Name>
              <cac:ClassifiedTaxCategory><cbc:ID>S</cbc:ID><cbc:Percent>9.5</cbc:Percent><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:ClassifiedTaxCategory>
            </cac:Item>
            <cac:Price><cbc:PriceAmount currencyID="EUR">25.125</cbc:PriceAmount></cac:Price>
          </cac:InvoiceLine>
        </Invoice>
        """);

    /// <summary>One line, one allowance and one charge in a VAT category that charges no VAT.</summary>
    public static XDocument WithoutVat(string category)
    {
        var outOfScope = category == "O";
        var percent = outOfScope ? "" : "<cbc:Percent>0</cbc:Percent>";
        var scheme = "<cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme>";
        var reason = category == "Z" ? "" : "<cbc:TaxExemptionReason>Reason given for the test</cbc:TaxExemptionReason>";
        var item = $"<cbc:ID>{category}</cbc:ID>{percent}{scheme}";

        string VatNumber(string number) => outOfScope ? "" : $"<cac:PartyTaxScheme><cbc:CompanyID>{number}</cbc:CompanyID>{scheme}</cac:PartyTaxScheme>";
        string Party(string name, string country, string vat) => $"""
            <cac:Party>
              <cac:PostalAddress><cac:Country><cbc:IdentificationCode>{country}</cbc:IdentificationCode></cac:Country></cac:PostalAddress>
              {vat}
              <cac:PartyLegalEntity><cbc:RegistrationName>{name}</cbc:RegistrationName>{(name == "Seller" ? "<cbc:CompanyID>7654321</cbc:CompanyID>" : "")}</cac:PartyLegalEntity>
            </cac:Party>
            """;
        string AllowanceCharge(string isCharge, string amount) => $"""
            <cac:AllowanceCharge>
              <cbc:ChargeIndicator>{isCharge}</cbc:ChargeIndicator><cbc:AllowanceChargeReason>Test</cbc:AllowanceChargeReason>
              <cbc:Amount currencyID="EUR">{amount}</cbc:Amount><cac:TaxCategory>{item}</cac:TaxCategory>
            </cac:AllowanceCharge>
            """;

        return XDocument.Parse($"""
            <Invoice {Declarations}>
              <cbc:CustomizationID>urn:cen.eu:en16931:2017</cbc:CustomizationID>
              <cbc:ID>2026-{category}</cbc:ID>
              <cbc:IssueDate>2026-03-31</cbc:IssueDate>
              <cbc:InvoiceTypeCode>380</cbc:InvoiceTypeCode>
              <cbc:DocumentCurrencyCode>EUR</cbc:DocumentCurrencyCode>
              <cac:AccountingSupplierParty>{Party("Seller", "SI", VatNumber("SI12345678"))}</cac:AccountingSupplierParty>
              <cac:AccountingCustomerParty>{Party("Buyer", "DE", VatNumber("DE123456789"))}</cac:AccountingCustomerParty>
              <cac:Delivery>
                <cbc:ActualDeliveryDate>2026-03-30</cbc:ActualDeliveryDate>
                <cac:DeliveryLocation><cac:Address><cac:Country><cbc:IdentificationCode>DE</cbc:IdentificationCode></cac:Country></cac:Address></cac:DeliveryLocation>
              </cac:Delivery>
              {AllowanceCharge("false", "10.00")}
              {AllowanceCharge("true", "5.00")}
              <cac:TaxTotal>
                <cbc:TaxAmount currencyID="EUR">0.00</cbc:TaxAmount>
                <cac:TaxSubtotal>
                  <cbc:TaxableAmount currencyID="EUR">95.00</cbc:TaxableAmount><cbc:TaxAmount currencyID="EUR">0.00</cbc:TaxAmount>
                  <cac:TaxCategory><cbc:ID>{category}</cbc:ID>{percent}{reason}{scheme}</cac:TaxCategory>
                </cac:TaxSubtotal>
              </cac:TaxTotal>
              <cac:LegalMonetaryTotal>
                <cbc:LineExtensionAmount currencyID="EUR">100.00</cbc:LineExtensionAmount>
                <cbc:TaxExclusiveAmount currencyID="EUR">95.00</cbc:TaxExclusiveAmount>
                <cbc:TaxInclusiveAmount currencyID="EUR">95.00</cbc:TaxInclusiveAmount>
                <cbc:AllowanceTotalAmount currencyID="EUR">10.00</cbc:AllowanceTotalAmount>
                <cbc:ChargeTotalAmount currencyID="EUR">5.00</cbc:ChargeTotalAmount>
                <cbc:PayableAmount currencyID="EUR">95.00</cbc:PayableAmount>
              </cac:LegalMonetaryTotal>
              <cac:InvoiceLine>
                <cbc:ID>1</cbc:ID><cbc:InvoicedQuantity unitCode="C62">1</cbc:InvoicedQuantity><cbc:LineExtensionAmount currencyID="EUR">100.00</cbc:LineExtensionAmount>
                <cac:Item><cbc:Name>Test item</cbc:Name><cac:ClassifiedTaxCategory>{item}</cac:ClassifiedTaxCategory></cac:Item>
                <cac:Price><cbc:PriceAmount currencyID="EUR">100.00</cbc:PriceAmount></cac:Price>
              </cac:InvoiceLine>
            </Invoice>
            """);
    }

    /// <summary>Turns a test invoice into the equivalent credit note.</summary>
    public static XDocument ToCreditNote(XDocument invoice)
    {
        var copy = new XDocument(invoice);
        copy.Root!.Elements().Where(e => e.Name.LocalName == "DueDate").Remove();
        foreach (var e in copy.Descendants().ToList())
        {
            e.Name = e.Name.LocalName switch
            {
                "Invoice" => XName.Get("CreditNote", CreditNoteNamespace),
                "InvoiceLine" => e.Name.Namespace + "CreditNoteLine",
                "InvoicedQuantity" => e.Name.Namespace + "CreditedQuantity",
                "InvoiceTypeCode" => e.Name.Namespace + "CreditNoteTypeCode",
                _ => e.Name,
            };
            if (e.Name.LocalName == "CreditNoteTypeCode" && e.Value == "380")
                e.Value = "381";
        }

        copy.Root.Attributes("xmlns").Remove();
        return copy;
    }

    public static ValidationResult Validate(this XDocument document, ValidatorOptions? options = null)
    {
        using var stream = new MemoryStream();
        document.Save(stream);
        stream.Position = 0;
        return new EInvoiceValidator(options).Validate(stream);
    }

    public static string[] RuleIds(this ValidationResult result) => [.. result.Findings.Select(f => f.RuleId).Distinct().Order(StringComparer.Ordinal)];

    // Editing helpers. Each takes an XPath relative to the root and fails loudly when it matches nothing.

    public static XDocument Remove(this XDocument document, string path)
    {
        document.Select(path).ForEach(e => e.Remove());
        return document;
    }

    public static XDocument Set(this XDocument document, string path, string value)
    {
        document.Select(path).ForEach(e => e.Value = value);
        return document;
    }

    public static XDocument SetAttribute(this XDocument document, string path, string name, string? value)
    {
        document.Select(path).ForEach(e => e.SetAttributeValue(name, value));
        return document;
    }

    public static XDocument AddXml(this XDocument document, string path, string xml)
    {
        var added = XElement.Parse($"<x {Declarations}>{xml}</x>").Elements().ToList();
        document.Select(path).ForEach(e => e.Add(added));
        return document;
    }

    private static List<XElement> Select(this XDocument document, string path)
    {
        var matches = document.Root!.XPathSelectElements(path, Namespaces).ToList();
        return matches.Count > 0 ? matches : throw new InvalidOperationException($"'{path}' matches nothing in the test invoice.");
    }

    private static XmlNamespaceManager CreateNamespaces()
    {
        var manager = new XmlNamespaceManager(new NameTable());
        manager.AddNamespace("cac", "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2");
        manager.AddNamespace("cbc", "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2");
        return manager;
    }
}
