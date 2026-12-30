namespace EInvoiceExplainer;

/// <summary>The UBL document type that was read.</summary>
public enum DocumentType
{
    /// <summary>The file could not be read as a UBL invoice or credit note.</summary>
    Unknown,

    /// <summary>UBL Invoice.</summary>
    Invoice,

    /// <summary>UBL CreditNote.</summary>
    CreditNote,
}

/// <summary>
/// The outcome of checking one document. Having no errors means that none of the implemented rules failed.
/// It does not mean the invoice is fully EN 16931 compliant.
/// </summary>
/// <param name="DocumentType">What kind of document was read.</param>
/// <param name="DocumentId">The invoice number, or null when missing or unreadable.</param>
/// <param name="Findings">Problems in document order.</param>
public sealed record ValidationResult(
    DocumentType DocumentType,
    string? DocumentId,
    IReadOnlyList<Finding> Findings)
{
    /// <summary>True when at least one finding is an error.</summary>
    public bool HasErrors => Findings.Any(f => f.Severity == Severity.Error);
}
