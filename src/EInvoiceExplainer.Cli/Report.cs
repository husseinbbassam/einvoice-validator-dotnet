using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EInvoiceExplainer.Cli;

internal sealed record CheckedFile(string Path, ValidationResult Result);

/// <summary>Writes results as text for people or JSON for scripts.</summary>
internal static class Report
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        // Keeps quotes and letters such as č readable. The output is a JSON file, never embedded in HTML.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static string ToolVersion { get; } =
        typeof(Report).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    public static void WriteText(TextWriter output, IReadOnlyList<CheckedFile> files)
    {
        foreach (var (path, result) in files)
        {
            if (result.Findings.Count == 0)
            {
                output.WriteLine($"{path}: no problems found");
                continue;
            }

            output.WriteLine($"{path}: {Count(result.Findings, Severity.Error)} error(s), {Count(result.Findings, Severity.Warning)} warning(s)");
            foreach (var f in result.Findings)
            {
                output.WriteLine();
                output.WriteLine($"  {f.Severity.ToString().ToLowerInvariant()} {f.RuleId} at line {f.Line}: {f.Location}");
                output.WriteLine($"    Problem: {f.Explanation}");
                output.WriteLine($"    Fix:     {f.Hint}");
            }

            output.WriteLine();
        }

        var all = files.SelectMany(f => f.Result.Findings).ToList();
        output.WriteLine($"Checked {files.Count} file(s) against {EInvoiceValidator.Rules.Count} rules: {Count(all, Severity.Error)} error(s), {Count(all, Severity.Warning)} warning(s).");
        output.WriteLine("This covers part of EN 16931. A clean result is not proof of compliance.");
    }

    public static void WriteJson(TextWriter output, IReadOnlyList<CheckedFile> files)
    {
        var all = files.SelectMany(f => f.Result.Findings).ToList();
        var report = new
        {
            SchemaVersion = 1,
            ToolVersion,
            ComparedWith = EInvoiceValidator.ReferenceArtefacts,
            FullCompliance = "not checked",
            Summary = new { Files = files.Count, Errors = Count(all, Severity.Error), Warnings = Count(all, Severity.Warning) },
            Files = files.Select(f => new { f.Path, f.Result.DocumentType, f.Result.DocumentId, f.Result.HasErrors, f.Result.Findings }),
        };
        output.WriteLine(JsonSerializer.Serialize(report, JsonOptions));
    }

    private static int Count(IEnumerable<Finding> findings, Severity severity) => findings.Count(f => f.Severity == severity);
}
