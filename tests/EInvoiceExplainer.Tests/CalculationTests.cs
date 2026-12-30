using EInvoiceExplainer.Rules;
using EInvoiceExplainer.Xml;

namespace EInvoiceExplainer.Tests;

/// <summary>Limits, rounding and wording of the calculation rules.</summary>
public class CalculationTests
{
    [Theory]
    [InlineData("0.005", "0.01")]
    [InlineData("0.0049", "0.00")]
    [InlineData("2.675", "2.68")] // binary floating point gives 2.67
    [InlineData("-0.125", "-0.12")]
    [InlineData("-0.126", "-0.13")]
    public void Rounds_halves_up(string value, string expected) =>
        Assert.Equal(Ubl.ParseNumber(expected), TotalsRules.Round(Ubl.ParseNumber(value)!.Value));

    [Theory]
    [InlineData("203.28", false)] // 0.99 above 202.29
    [InlineData("203.29", true)] // 1.00 above
    [InlineData("201.30", false)]
    [InlineData("201.29", true)]
    public void Vat_amount_tolerance_is_below_one(string vat, bool isReported) =>
        Assert.Equal(isReported, TestInvoices.Full().Set("cac:TaxTotal[1]/cac:TaxSubtotal[1]/cbc:TaxAmount", vat).Validate().RuleIds().Contains("BR-CO-17"));

    [Theory]
    [InlineData("101.49", false)]
    [InlineData("101.50", true)]
    [InlineData("99.51", false)]
    [InlineData("99.50", true)]
    public void Standard_rate_taxable_amount_tolerance_is_below_one(string taxable, bool isReported) =>
        Assert.Equal(isReported, TestInvoices.Full().Set("cac:TaxTotal[1]/cac:TaxSubtotal[2]/cbc:TaxableAmount", taxable).Validate().RuleIds().Contains("BR-S-08"));

    [Fact]
    public void Adds_up_amounts_that_binary_floating_point_cannot()
    {
        // Ten lines of 0.10 are 1.00 in decimal and 0.9999999999999999 in double.
        var document = TestInvoices.WithoutVat("Z").Remove("cac:AllowanceCharge").Set("cac:InvoiceLine/cbc:LineExtensionAmount", "0.10");
        var line = document.Root!.Elements().Last();
        for (var i = 0; i < 9; i++)
            document.Root.Add(new System.Xml.Linq.XElement(line));
        foreach (var name in new[] { "LineExtensionAmount", "TaxExclusiveAmount", "TaxInclusiveAmount", "PayableAmount" })
            document.Set($"cac:LegalMonetaryTotal/cbc:{name}", "1.00");
        document.Remove("cac:LegalMonetaryTotal/cbc:AllowanceTotalAmount").Remove("cac:LegalMonetaryTotal/cbc:ChargeTotalAmount");
        document.Set("cac:TaxTotal/cac:TaxSubtotal/cbc:TaxableAmount", "1.00");

        Assert.Empty(document.Validate().Findings);
    }

    [Fact]
    public void Explains_a_wrong_total_with_the_numbers_from_the_invoice()
    {
        var finding = Assert.Single(TestInvoices.Full().Set("cac:LegalMonetaryTotal/cbc:PayableAmount", "1231.84").Validate().Findings);

        Assert.Equal("BR-CO-16", finding.RuleId);
        Assert.Equal("/Invoice/cac:LegalMonetaryTotal/cbc:PayableAmount", finding.Location);
        Assert.Equal("PayableAmount is 1231.84, but total with VAT 1231.84 - prepaid 231.80 + rounding -0.04 = 1000.00. Difference: 231.84.", finding.Explanation);
    }

    [Fact]
    public void Locates_the_line_at_fault()
    {
        var finding = Assert.Single(TestInvoices.Full().Remove("cac:InvoiceLine[2]/cac:Item/cbc:Name").Validate().Findings);
        Assert.Equal("/Invoice/cac:InvoiceLine[2]", finding.Location);
    }

    [Fact]
    public void Suggests_the_right_code()
    {
        var finding = TestInvoices.Full().Set("cac:Delivery/cac:DeliveryLocation/cac:Address/cac:Country/cbc:IdentificationCode", "UK").Validate().Findings.Single();
        Assert.Contains("Did you mean GB?", finding.Hint);
    }

    [Fact]
    public void Never_repeats_a_card_number()
    {
        var finding = TestInvoices.Full().Set("cac:PaymentMeans/cac:CardAccount/cbc:PrimaryAccountNumberID", "4111111111111111").Validate().Findings.Single();
        Assert.Equal(Severity.Warning, finding.Severity);
        Assert.DoesNotContain("4111", finding.Explanation + finding.Hint);
    }

    [Fact]
    public void Accepts_the_greek_vat_prefix() =>
        Assert.Empty(TestInvoices.Full().Set("cac:AccountingSupplierParty/cac:Party/cac:PartyTaxScheme/cbc:CompanyID", "EL123456789").Validate().Findings);

    [Fact]
    public void Accepts_dates_with_a_time_zone_and_numeric_booleans()
    {
        var document = TestInvoices.Full().Set("cbc:IssueDate", "2026-03-31+02:00").Set("cbc:DueDate", "2026-04-30Z");
        document.Set("cac:AllowanceCharge[cbc:ChargeIndicator='true']/cbc:ChargeIndicator", "1");
        Assert.Empty(document.Validate().Findings);
    }
}
