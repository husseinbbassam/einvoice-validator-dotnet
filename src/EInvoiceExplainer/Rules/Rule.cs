using System.Xml.Linq;
using EInvoiceExplainer.Xml;

namespace EInvoiceExplainer.Rules;

/// <summary>A broken rule at one place in the document.</summary>
/// <param name="At">The element at fault, or its parent when the element is missing.</param>
/// <param name="Explanation">What is wrong, with values from the invoice.</param>
/// <param name="Hint">What to change.</param>
internal sealed record Problem(XElement At, string Explanation, string Hint);

/// <summary>A rule: its description plus a function that yields one problem per violation.</summary>
internal sealed record Rule(RuleInfo Info, Func<UblDocument, IEnumerable<Problem>> Check)
{
    public Rule(string id, RuleGroup group, string title, Func<UblDocument, IEnumerable<Problem>> check, Severity severity = Severity.Error)
        : this(new RuleInfo(id, group, severity, title), check)
    {
    }

    public Finding ToFinding(Problem problem, UblDocument document)
    {
        var (line, column) = UblDocument.Position(problem.At);
        return new Finding(Info.Id, Info.Severity, document.Locate(problem.At), line, column, problem.Explanation, problem.Hint);
    }

    /// <summary>Yields the problem when it is not null. Lets a rule body stay a single expression.</summary>
    public static IEnumerable<Problem> When(bool broken, Func<Problem> problem) => broken ? [problem()] : [];
}
