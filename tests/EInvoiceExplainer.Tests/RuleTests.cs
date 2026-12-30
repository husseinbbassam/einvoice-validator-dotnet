namespace EInvoiceExplainer.Tests;

public class RuleTests
{
    public static TheoryData<int, string> Cases
    {
        get
        {
            var data = new TheoryData<int, string>();
            for (var i = 0; i < RuleCases.All.Count; i++)
                data.Add(i, $"{RuleCases.All[i].RuleId} {RuleCases.All[i].Name}");
            return data;
        }
    }

    public static TheoryData<string> CategoriesWithoutVat => ["Z", "E", "AE", "K", "G", "O"];

    [Fact]
    public void Full_invoice_and_credit_note_have_no_findings()
    {
        Assert.Empty(TestInvoices.Full().Validate().Findings);
        Assert.Empty(TestInvoices.ToCreditNote(TestInvoices.Full()).Validate().Findings);
    }

    [Theory]
    [MemberData(nameof(CategoriesWithoutVat))]
    public void Invoices_without_vat_have_no_findings(string category)
    {
        Assert.Empty(TestInvoices.WithoutVat(category).Validate().Findings);
        Assert.Empty(TestInvoices.ToCreditNote(TestInvoices.WithoutVat(category)).Validate().Findings);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Broken_invoice_triggers_exactly_the_expected_rules(int index, string name) => CheckCase(index, name, asCreditNote: false);

    [Theory]
    [MemberData(nameof(Cases))]
    public void Broken_credit_note_triggers_exactly_the_expected_rules(int index, string name) => CheckCase(index, name, asCreditNote: true);

    [Fact]
    public void Every_rule_has_a_case()
    {
        // The two EIV rules about unreadable files are covered by SafeXmlTests.
        var covered = RuleCases.All.Select(c => c.RuleId).Concat(["EIV-XML", "EIV-ROOT"]).ToHashSet();
        Assert.All(EInvoiceValidator.Rules, rule => Assert.Contains(rule.Id, covered));
    }

    [Fact]
    public void Every_rule_is_in_the_coverage_table_with_its_current_title()
    {
        var table = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "rule-coverage.md"));
        Assert.All(EInvoiceValidator.Rules, r =>
            Assert.Contains($"| {r.Id} | {r.Severity.ToString().ToLowerInvariant()} | {r.Title} |", table));
    }

    [Fact]
    public void Rule_ids_are_unique() =>
        Assert.Equal(EInvoiceValidator.Rules.Count, EInvoiceValidator.Rules.Select(r => r.Id).Distinct().Count());

    private static void CheckCase(int index, string name, bool asCreditNote)
    {
        var testCase = RuleCases.All[index];
        var document = asCreditNote ? TestInvoices.ToCreditNote(testCase.Invoice()) : testCase.Invoice();
        var result = document.Validate();

        string[] expected = [.. testCase.AlsoFires.Append(testCase.RuleId).Order(StringComparer.Ordinal)];
        Assert.True(expected.SequenceEqual(result.RuleIds()),
            $"{name}: expected {string.Join(", ", expected)} but got {string.Join(", ", result.RuleIds())}");
        Assert.All(result.Findings, f =>
        {
            Assert.NotEmpty(f.Explanation);
            Assert.NotEmpty(f.Hint);
            Assert.True(f.Line > 0 && f.Column > 0);
            Assert.StartsWith(asCreditNote ? "/CreditNote" : "/Invoice", f.Location);
        });
    }
}
