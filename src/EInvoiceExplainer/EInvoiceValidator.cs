using EInvoiceExplainer.Rules;
using EInvoiceExplainer.Xml;

namespace EInvoiceExplainer;

/// <summary>
/// Checks UBL 2.1 invoices and credit notes against the rules in <see cref="Rules"/>.
/// Instances hold no state between calls and can be shared between threads.
/// </summary>
public sealed class EInvoiceValidator(ValidatorOptions? options = null)
{
    private readonly ValidatorOptions _options = options ?? new ValidatorOptions();

    /// <summary>Version of the official validation artefacts the rules were compared with.</summary>
    public const string ReferenceArtefacts = "EN 16931 validation artefacts 1.3.17 (UBL)";

    /// <summary>Every rule this library checks. Anything not listed here is not checked.</summary>
    public static IReadOnlyList<RuleInfo> Rules { get; } =
        [.. SafeXmlReader.Rules, .. RuleCatalog.All.Select(r => r.Info)];

    /// <summary>Checks a file. Missing files and access errors throw the usual I/O exceptions.</summary>
    public ValidationResult ValidateFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Validate(stream);
    }

    /// <summary>
    /// Checks a document from a stream, which is read but not closed.
    /// Unreadable XML produces a finding, not an exception.
    /// </summary>
    public ValidationResult Validate(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var (document, failure) = SafeXmlReader.Read(stream, _options);
        if (document is null)
            return new ValidationResult(DocumentType.Unknown, null, [failure!]);

        var findings = RuleCatalog.All
            .SelectMany(rule => rule.Check(document).Select(problem => rule.ToFinding(problem, document)))
            .OrderBy(f => f.Line)
            .ThenBy(f => f.Column)
            .ToList();

        var id = document.Root.TextAt("cbc:ID");
        return new ValidationResult(
            document.IsCreditNote ? DocumentType.CreditNote : DocumentType.Invoice,
            id.Length == 0 ? null : id,
            findings);
    }
}
