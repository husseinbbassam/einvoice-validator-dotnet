namespace EInvoiceExplainer.Tests;

/// <summary>Keeps the files in samples/ in step with the README.</summary>
public class SampleTests
{
    private static ValidationResult Validate(string name) =>
        new EInvoiceValidator().ValidateFile(Path.Combine(AppContext.BaseDirectory, "samples", name));

    [Theory]
    [InlineData("valid/invoice.xml")]
    [InlineData("valid/credit-note.xml")]
    [InlineData("valid/reverse-charge.xml")]
    public void Valid_samples_have_no_findings(string name) => Assert.Empty(Validate(name).Findings);

    [Theory]
    [InlineData("invalid/wrong-totals.xml", "BR-CO-10", "BR-CO-13", "BR-CO-16")]
    [InlineData("invalid/missing-fields.xml", "BR-02", "BR-07", "BR-23", "BR-CO-26")]
    [InlineData("invalid/wrong-codes.xml", "BR-CL-01", "BR-CL-14", "BR-CL-16", "BR-CL-20")]
    public void Invalid_samples_have_the_documented_findings(string name, params string[] expected) =>
        Assert.Equal(expected, Validate(name).RuleIds());
}
