using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;
using Wmhelp.XPath2;

namespace CompareWithOfficial;

/// <summary>
/// Evaluates the official Schematron file as data. It does what a Schematron processor does for the parts this file
/// uses: within a pattern each node is handled by the first rule whose context matches it, and an assertion fails
/// when its test is not true. No downloaded script or stylesheet is executed.
/// </summary>
internal sealed class OfficialRules
{
    private static readonly XNamespace Sch = "http://purl.oclc.org/dsdl/schematron";

    private sealed record Assertion(string Id, string Test, XPath2Expression Expression);
    private sealed record ContextRule(XPath2Expression Context, List<Assertion> Assertions);

    private readonly List<List<ContextRule>> _patterns = [];

    public OfficialRules(string schematronPath)
    {
        var schema = Load(schematronPath).Root!;
        var namespaces = new XmlNamespaceManager(new NameTable());
        foreach (var ns in schema.Elements(Sch + "ns"))
            namespaces.AddNamespace(ns.Attribute("prefix")!.Value, ns.Attribute("uri")!.Value);

        if (schema.Descendants(Sch + "let").Any() || schema.Descendants(Sch + "report").Any())
            throw new NotSupportedException("This Schematron file uses features the comparison tool does not support.");

        foreach (var pattern in schema.Elements(Sch + "pattern"))
        {
            _patterns.Add([.. pattern.Elements(Sch + "rule").Select(rule => new ContextRule(
                XPath2Expression.Compile(ToSelection(rule.Attribute("context")!.Value), namespaces),
                [.. rule.Elements(Sch + "assert").Select(a => new Assertion(a.Attribute("id")!.Value, a.Attribute("test")!.Value,
                    XPath2Expression.Compile($"boolean({a.Attribute("test")!.Value})", namespaces)))]))]);
        }
    }

    public IReadOnlySet<string> Ids => _patterns.SelectMany(p => p).SelectMany(r => r.Assertions).Select(a => a.Id).ToHashSet();

    /// <summary>Test expression of a rule, used to compare code lists.</summary>
    public string TestOf(string id) => _patterns.SelectMany(p => p).SelectMany(r => r.Assertions).First(a => a.Id == id).Test;

    /// <summary>
    /// IDs of failed rules, limited to <paramref name="ids"/>. A test that raises an error, for example because a
    /// number cannot be read, is returned separately. A real processor would stop there.
    /// </summary>
    public (HashSet<string> Failed, HashSet<string> Errors) Validate(XDocument document, IReadOnlySet<string> ids)
    {
        var failed = new HashSet<string>();
        var errors = new HashSet<string>();
        // XPathDocument gives stable node identity and fast navigation.
        using var reader = document.CreateReader();
        var root = new XPathDocument(reader).CreateNavigator();

        foreach (var pattern in _patterns)
        {
            // Earlier rules decide which nodes later ones see, but rules after the last requested one do not matter.
            var needed = pattern.FindLastIndex(r => r.Assertions.Any(a => ids.Contains(a.Id))) + 1;
            var handled = new HashSet<XPathNavigator>(XPathNavigator.NavigatorComparer.Cast());
            foreach (var rule in pattern.Take(needed))
            {
                foreach (var node in root.XPath2SelectNodes(rule.Context).Cast<XPathNavigator>().Select(n => n.Clone()).ToList())
                {
                    if (!handled.Add(node))
                        continue;
                    foreach (var assertion in rule.Assertions.Where(a => ids.Contains(a.Id)))
                    {
                        try
                        {
                            if (!(bool)node.XPath2Evaluate(assertion.Expression))
                                failed.Add(assertion.Id);
                        }
                        catch (Exception e) when (e is XPath2Exception or FormatException or InvalidCastException or OverflowException)
                        {
                            errors.Add(assertion.Id);
                        }
                    }
                }
            }
        }

        return (failed, errors);
    }

    public static XDocument Load(string path)
    {
        using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader);
    }

    /// <summary>A context is an XSLT match pattern. Turn "a | /b" into the path "//a | /b" that selects the same nodes.</summary>
    private static string ToSelection(string pattern)
    {
        var parts = new List<string>();
        var depth = 0;
        var start = 0;
        for (var i = 0; i < pattern.Length; i++)
        {
            depth += pattern[i] switch { '[' or '(' => 1, ']' or ')' => -1, _ => 0 };
            if (pattern[i] == '|' && depth == 0)
            {
                parts.Add(pattern[start..i]);
                start = i + 1;
            }
        }

        parts.Add(pattern[start..]);
        return string.Join(" | ", parts.Select(p => p.Trim()).Select(p => p.StartsWith('/') ? p : "//" + p));
    }
}

file static class ComparerExtensions
{
    /// <summary>NavigatorComparer compares node positions but is not generic.</summary>
    public static IEqualityComparer<XPathNavigator> Cast(this System.Collections.IEqualityComparer comparer) =>
        EqualityComparer<XPathNavigator>.Create((a, b) => comparer.Equals(a, b), comparer.GetHashCode);
}
