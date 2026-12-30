using System.Text;

namespace EInvoiceExplainer.Tests;

/// <summary>Invoices come from outside, so hostile and broken files must give a finding and nothing worse.</summary>
public class SafeXmlTests
{
    private static ValidationResult Validate(string xml, ValidatorOptions? options = null) =>
        new EInvoiceValidator(options).Validate(new MemoryStream(Encoding.UTF8.GetBytes(xml)));

    [Theory]
    [InlineData("")]
    [InlineData("not xml")]
    [InlineData("<Invoice>")]
    [InlineData("<a/><b/>")]
    public void Reports_malformed_xml(string xml)
    {
        var result = Validate(xml);
        Assert.Equal("EIV-XML", Assert.Single(result.Findings).RuleId);
        Assert.Equal(DocumentType.Unknown, result.DocumentType);
        Assert.True(result.HasErrors);
    }

    [Fact]
    public void Refuses_external_entities()
    {
        var secret = Path.GetTempFileName();
        try
        {
            File.WriteAllText(secret, "TOP-SECRET");
            var result = Validate($"<!DOCTYPE Invoice [<!ENTITY x SYSTEM \"{new Uri(secret)}\">]><Invoice>&x;</Invoice>");
            var finding = Assert.Single(result.Findings);
            Assert.Equal("EIV-XML", finding.RuleId);
            Assert.DoesNotContain("TOP-SECRET", finding.Explanation);
        }
        finally
        {
            File.Delete(secret);
        }
    }

    [Fact]
    public void Refuses_entity_expansion_attacks() =>
        Assert.Equal("EIV-XML", Validate("<!DOCTYPE a [<!ENTITY a \"aaaaaaaaaa\"><!ENTITY b \"&a;&a;&a;&a;&a;&a;\">]><a>&b;</a>").Findings.Single().RuleId);

    [Fact]
    public void Refuses_files_over_the_size_limit()
    {
        var xml = $"<a>{new string('x', 2000)}</a>";
        Assert.Contains("larger than the limit", Validate(xml, new ValidatorOptions { MaxBytes = 1000 }).Findings.Single().Explanation);
        Assert.Equal("EIV-ROOT", Validate(xml, new ValidatorOptions { MaxBytes = 3000 }).Findings.Single().RuleId);
    }

    [Fact]
    public void Refuses_deep_nesting()
    {
        var xml = string.Concat(Enumerable.Repeat("<a>", 100_000)) + string.Concat(Enumerable.Repeat("</a>", 100_000));
        Assert.Contains("nested", Validate(xml).Findings.Single().Explanation);
    }

    [Fact]
    public void Reports_other_xml_documents() =>
        Assert.Equal("EIV-ROOT", Validate("<Order xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Order-2\"/>").Findings.Single().RuleId);

    [Fact]
    public void An_empty_invoice_gives_findings_and_no_exception() =>
        Assert.True(Validate("<Invoice xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Invoice-2\"/>").HasErrors);

    [Fact]
    public void Removes_terminal_control_characters_from_quoted_values()
    {
        // U+009B starts an escape sequence in some terminals and is allowed in XML 1.0.
        var finding = TestInvoices.Full().Set("cbc:DueDate", "\u009B31m\n::error::fake").Validate().Findings.Single();
        Assert.DoesNotContain(finding.Explanation, char.IsControl);
    }

    [Theory]
    [InlineData("999999999999999")]
    [InlineData("-999999999999999")]
    [InlineData("1000000000000001")]
    [InlineData("79228162514264337593543950335")]
    [InlineData("99999999999999999999999999999999999999")]
    [InlineData("")]
    [InlineData("NaN")]
    [InlineData("1,000.00")]
    public void Extreme_or_odd_numbers_never_throw(string value)
    {
        foreach (var name in new[] { "Percent", "LineExtensionAmount", "TaxAmount", "TaxableAmount", "Amount", "PrepaidAmount" })
            Assert.True(TestInvoices.Full().Set($"//cbc:{name}", value).Validate().HasErrors);
        Assert.True(TestInvoices.Full().Set("//cbc:*[contains(local-name(), 'Amount') or local-name() = 'Percent']", value).Validate().HasErrors);
    }

    [Fact]
    public void Removing_any_single_element_never_throws()
    {
        var count = TestInvoices.Full().Root!.Descendants().Count();
        for (var i = 0; i < count; i++)
        {
            var document = TestInvoices.Full();
            document.Root!.Descendants().ElementAt(i).Remove();
            document.Validate();
        }
    }
}
