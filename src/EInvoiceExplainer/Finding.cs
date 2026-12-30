namespace EInvoiceExplainer;

/// <summary>How serious a finding is.</summary>
public enum Severity
{
    /// <summary>Worth checking, but a receiver should not reject the invoice for it.</summary>
    Warning,

    /// <summary>The invoice breaks a rule and is likely to be rejected.</summary>
    Error,
}

/// <summary>One problem found in an invoice.</summary>
/// <param name="RuleId">EN 16931 rule ID such as <c>BR-CO-15</c>, or an <c>EIV-</c> ID for this tool's own checks.</param>
/// <param name="Severity">How serious the problem is.</param>
/// <param name="Location">XPath-like location of the element, or of its parent when the element is missing.</param>
/// <param name="Line">1-based line in the XML file, or 0 when unknown.</param>
/// <param name="Column">1-based column in the XML file, or 0 when unknown.</param>
/// <param name="Explanation">What is wrong, in plain language, with values from the invoice.</param>
/// <param name="Hint">What to change.</param>
public sealed record Finding(
    string RuleId,
    Severity Severity,
    string Location,
    int Line,
    int Column,
    string Explanation,
    string Hint);
