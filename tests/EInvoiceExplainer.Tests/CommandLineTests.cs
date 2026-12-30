using System.Text.Json;
using EInvoiceExplainer.Cli;

namespace EInvoiceExplainer.Tests;

public sealed class CommandLineTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("einvoice-tests").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static (int ExitCode, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        return (CommandLine.Run(args, output, error), output.ToString(), error.ToString());
    }

    private string Save(string name, System.Xml.Linq.XDocument document)
    {
        var path = Path.Combine(_folder, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        document.Save(path);
        return path;
    }

    private static System.Xml.Linq.XDocument WithWarning() =>
        TestInvoices.Full().Set("cac:PaymentMeans/cac:CardAccount/cbc:PrimaryAccountNumberID", "4111111111111111");

    [Fact]
    public void Clean_file_gives_exit_code_0_without_claiming_compliance()
    {
        var (exitCode, output, _) = Run(Save("ok.xml", TestInvoices.Full()));
        Assert.Equal(0, exitCode);
        Assert.Contains("no problems found", output);
        Assert.Contains("not proof of compliance", output);
    }

    [Fact]
    public void Broken_file_gives_exit_code_1_and_an_explanation()
    {
        var (exitCode, output, _) = Run(Save("bad.xml", TestInvoices.Full().Remove("cbc:ID")));
        Assert.Equal(1, exitCode);
        Assert.Contains("error BR-02 at line ", output);
        Assert.Contains("Fix:", output);
    }

    [Fact]
    public void Warnings_fail_only_when_asked()
    {
        var path = Save("warning.xml", WithWarning());
        Assert.Equal(0, Run(path).ExitCode);
        Assert.Equal(1, Run(path, "--fail-on", "warning").ExitCode);
    }

    [Fact]
    public void Folders_are_searched_with_subfolders_and_files_are_checked_once()
    {
        Save("a.xml", TestInvoices.Full());
        var nested = Save(Path.Combine("sub", "b.XML"), TestInvoices.Full());
        File.WriteAllText(Path.Combine(_folder, "notes.txt"), "ignored");
        Assert.Contains("Checked 2 file(s)", Run(_folder, nested).Output);
    }

    [Fact]
    public void Json_output_is_complete()
    {
        var (exitCode, output, _) = Run(Save("bad.xml", TestInvoices.Full().Remove("cbc:IssueDate")), "--format", "json");
        Assert.Equal(1, exitCode);

        var root = JsonDocument.Parse(output).RootElement;
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(1, root.GetProperty("summary").GetProperty("errors").GetInt32());
        var file = root.GetProperty("files")[0];
        Assert.Equal("invoice", file.GetProperty("documentType").GetString());
        Assert.Equal("2026-0042", file.GetProperty("documentId").GetString());
        var finding = file.GetProperty("findings")[0];
        Assert.Equal("BR-03", finding.GetProperty("ruleId").GetString());
        Assert.Equal("error", finding.GetProperty("severity").GetString());
        Assert.Equal("/Invoice", finding.GetProperty("location").GetString());
        Assert.True(finding.GetProperty("line").GetInt32() > 0);
        Assert.NotEmpty(finding.GetProperty("explanation").GetString()!);
        Assert.NotEmpty(finding.GetProperty("hint").GetString()!);
    }

    [Theory]
    [InlineData("does-not-exist.xml")]
    [InlineData("--format", "yaml")]
    [InlineData("--format")]
    [InlineData("--max-size", "0", "x.xml")]
    [InlineData("--unknown")]
    [InlineData("--format", "json")]
    public void Wrong_arguments_give_exit_code_2(params string[] args)
    {
        var (exitCode, output, error) = Run(args);
        Assert.Equal(2, exitCode);
        Assert.Empty(output);
        Assert.StartsWith("einvoice-explain: ", error);
    }

    [Fact]
    public void Folder_without_xml_gives_exit_code_2() => Assert.Equal(2, Run(_folder).ExitCode);

    [Fact]
    public void Lists_every_rule() =>
        Assert.Equal(EInvoiceValidator.Rules.Count, Run("--list-rules").Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
}
