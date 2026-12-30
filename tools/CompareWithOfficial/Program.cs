using System.Text.RegularExpressions;
using System.Xml.Linq;
using CompareWithOfficial;
using EInvoiceExplainer;
using EInvoiceExplainer.Tests;

// Compares this library with the official validation artefacts on the same documents and prints Markdown.
// Usage: CompareWithOfficial <folder of the unpacked official repository>
//        CompareWithOfficial --export <folder>   writes the project's own test invoices as files
if (args is ["--export", var target])
{
    foreach (var (name, document) in OwnDocuments())
        Save(Path.Combine(target, name + ".xml"), document);
    return 0;
}

if (args is not [var official])
{
    Console.Error.WriteLine("Usage: CompareWithOfficial <official repository folder> | --export <folder>");
    return 2;
}

var schematron = Path.Combine(official, "ubl/schematron/preprocessed/EN16931-UBL-validation-preprocessed.sch");
var rules = new OfficialRules(schematron);
// Compiled XPath2 expressions are not thread-safe, so every worker thread gets its own copy.
using var rulesPerThread = new ThreadLocal<OfficialRules>(() => new OfficialRules(schematron));
var workers = Math.Max(1, Environment.ProcessorCount / 2);
var ours = EInvoiceValidator.Rules.Select(r => r.Id).Where(id => !id.StartsWith("EIV-", StringComparison.Ordinal)).ToHashSet();
var shared = ours.Where(rules.Ids.Contains).ToHashSet();
Console.WriteLine($"Rules in this library that the official file also has: {shared.Count} of {ours.Count}.");
foreach (var id in ours.Except(shared))
    Console.WriteLine($"- Not in the official file: {id}");

Compare("Own test invoices and credit notes", OwnDocuments());
Compare("Valid test invoices with every element removed in turn", WithOneElementRemoved());
Compare("Official example files", Files("ubl/examples").Concat(Files("test/testfiles")));
CheckUnitTests();
CompareCodeLists();
PrintNotCovered();
return 0;

void Compare(string title, IEnumerable<(string Name, XDocument Document)> documents)
{
    var results = documents.AsParallel().AsOrdered().WithDegreeOfParallelism(workers).Select(d => (d.Name, Ours: Validate(d.Document), Official: rulesPerThread.Value!.Validate(d.Document, shared))).ToList();
    var differences = results.SelectMany(r => shared
        .Where(id => r.Ours.Contains(id) != (r.Official.Failed.Contains(id) || r.Official.Errors.Contains(id)))
        .Select(id => (Id: id, r.Name, Side: r.Ours.Contains(id) ? "only this library" : r.Official.Errors.Contains(id) ? "official: test raises an error" : "only official"))).ToList();

    Console.WriteLine($"\n## {title}\n");
    Console.WriteLine($"{results.Count} documents. Identical result for all {shared.Count} rules: {results.Count - differences.Select(d => d.Name).Distinct().Count()}. "
        + $"Same clean or not clean verdict: {results.Count(r => (r.Ours.Count == 0) == (r.Official.Failed.Count + r.Official.Errors.Count == 0))}. "
        + $"Clean according to both: {results.Count(r => r.Ours.Count == 0 && r.Official.Failed.Count + r.Official.Errors.Count == 0)}.\n");
    if (differences.Count == 0)
        return;
    Console.WriteLine("| Rule | Reported by | Documents | Examples |\n|---|---|---|---|");
    foreach (var group in differences.GroupBy(d => (d.Id, d.Side)).OrderBy(g => g.Key.Side).ThenBy(g => g.Key.Id, StringComparer.Ordinal))
        Console.WriteLine($"| {group.Key.Id} | {group.Key.Side} | {group.Count()} | {string.Join(", ", group.Take(3).Select(d => d.Name))} |");
}

// The official repository has small XML fragments with the expected outcome for one rule each.
void CheckUnitTests()
{
    XNamespace test = "http://difi.no/xsd/vefa/validator/1.0";
    var expectations = (
        from folder in new[] { "Invoice-unit-UBL", "CreditNote-unit-UBL" }
        from file in Directory.EnumerateFiles(Path.Combine(official, "test", folder), "*.xml").Order(StringComparer.Ordinal)
        from item in OfficialRules.Load(file).Descendants(test + "test").Select((element, index) => (element, index))
        let document = item.element.Elements().LastOrDefault(e => e.Name.Namespace != test)
        where document is not null
        from expected in item.element.Elements(test + "assert").Elements().Where(e => e.Name.LocalName is "success" or "error" or "warning")
        let id = expected.Value.Trim()
        where shared.Contains(id)
        select (Name: $"{folder.Split('-')[0]} {id} #{item.index + 1}", Id: id, Fails: expected.Name.LocalName != "success", Document: new XDocument(document))).ToList();

    var results = expectations.AsParallel().AsOrdered().WithDegreeOfParallelism(workers).Select(e =>
    {
        var result = rulesPerThread.Value!.Validate(e.Document, new HashSet<string> { e.Id });
        return (e.Name, e.Id, e.Fails, Ours: Validate(e.Document).Contains(e.Id), Official: result.Failed.Contains(e.Id) || result.Errors.Contains(e.Id));
    }).ToList();

    Console.WriteLine("\n## Official unit tests\n");
    Console.WriteLine($"{results.Count} expectations for {results.Select(r => r.Id).Distinct().Count()} shared rules. "
        + $"This library agrees with {results.Count(r => r.Ours == r.Fails)}. "
        + $"The comparison tool's evaluation of the official file agrees with {results.Count(r => r.Official == r.Fails)}.\n");
    Console.WriteLine("| Test | Expected | This library | Official file |\n|---|---|---|---|");
    foreach (var r in results.Where(r => r.Ours != r.Fails || r.Official != r.Fails))
        Console.WriteLine($"| {r.Name} | {Word(r.Fails)} | {Word(r.Ours)} | {Word(r.Official)} |");

    static string Word(bool fails) => fails ? "fails" : "passes";
}

void CompareCodeLists()
{
    Console.WriteLine("\n## Code lists\n");
    var lists = new (string Id, int Index, IReadOnlySet<string> Codes)[]
    {
        ("BR-CL-01", 0, EInvoiceExplainer.Rules.CodeLists.InvoiceTypes), ("BR-CL-01", 1, EInvoiceExplainer.Rules.CodeLists.CreditNoteTypes),
        ("BR-CL-03", 0, EInvoiceExplainer.Rules.CodeLists.Currencies), ("BR-CL-04", 0, EInvoiceExplainer.Rules.CodeLists.Currencies),
        ("BR-CL-05", 0, EInvoiceExplainer.Rules.CodeLists.Currencies), ("BR-CL-06", 0, EInvoiceExplainer.Rules.CodeLists.VatPointDates),
        ("BR-CL-14", 0, EInvoiceExplainer.Rules.CodeLists.Countries), ("BR-CL-15", 0, EInvoiceExplainer.Rules.CodeLists.Countries),
        ("BR-CL-16", 0, EInvoiceExplainer.Rules.CodeLists.PaymentMeans), ("BR-CL-17", 0, EInvoiceExplainer.Rules.CodeLists.VatCategories),
        ("BR-CL-18", 0, EInvoiceExplainer.Rules.CodeLists.VatCategories), ("BR-CL-19", 0, EInvoiceExplainer.Rules.CodeLists.AllowanceReasons),
        ("BR-CL-20", 0, EInvoiceExplainer.Rules.CodeLists.ChargeReasons),
    };
    foreach (var (id, index, codes) in lists)
    {
        var found = Regex.Matches(rules.TestOf(id), @"contains\(\s*'( [^']{3,})'")[index].Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        var missing = found.Except(codes).ToList();
        var extra = codes.Except(found).ToList();
        Console.WriteLine($"- {id}: {codes.Count} codes, " + (missing.Count + extra.Count == 0 ? "identical" : $"missing: {string.Join(' ', missing)}; extra: {string.Join(' ', extra)}"));
    }
}

void PrintNotCovered()
{
    var missing = rules.Ids.Except(ours).Order(StringComparer.Ordinal).ToList();
    Console.WriteLine($"\n## Official rules not covered: {missing.Count}\n");
    foreach (var group in missing.GroupBy(id => Regex.Replace(id, @"-?\d+[a-z]?$", "")))
        Console.WriteLine($"- {group.Key} ({group.Count()}): {string.Join(", ", group.Count() > 30 ? group.Take(3).Append("...") : group)}");
}

HashSet<string> Validate(XDocument document) => [.. document.Validate().RuleIds().Where(shared.Contains)];

IEnumerable<(string, XDocument)> Files(string folder) =>
    from path in Directory.EnumerateFiles(Path.Combine(official, folder)).Order(StringComparer.Ordinal)
    where Path.GetExtension(path).Equals(".xml", StringComparison.OrdinalIgnoreCase)
    let document = OfficialRules.Load(path)
    where document.Root!.Name.LocalName is "Invoice" or "CreditNote"
    select (Path.GetFileName(path), document);

static IEnumerable<(string Name, XDocument Document)> OwnDocuments()
{
    var valid = new[] { ("valid full", TestInvoices.Full()) }
        .Concat(new[] { "Z", "E", "AE", "K", "G", "O" }.Select(c => ($"valid {c}", TestInvoices.WithoutVat(c))));
    var broken = RuleCases.All.Select(c => ($"{c.RuleId} {c.Name}", c.Invoice()));
    foreach (var (name, invoice) in valid.Concat(broken))
    {
        yield return ($"invoice {name}", invoice);
        yield return ($"credit note {name}", TestInvoices.ToCreditNote(invoice));
    }
}

// Finds differences nobody thought of writing a case for.
static IEnumerable<(string Name, XDocument Document)> WithOneElementRemoved()
{
    var sources = new[] { "Z", "E", "AE", "K", "G", "O" }.Select(TestInvoices.WithoutVat).Prepend(TestInvoices.Full());
    foreach (var source in sources)
    {
        var id = source.Root!.Elements().First(e => e.Name.LocalName == "ID").Value;
        for (var i = 0; i < source.Root.Descendants().Count(); i++)
        {
            var copy = new XDocument(source);
            var removed = copy.Root!.Descendants().ElementAt(i);
            var name = $"{id} without {removed.Parent!.Name.LocalName}/{removed.Name.LocalName}";
            removed.Remove();
            yield return (name, copy);
        }
    }
}

static void Save(string path, XDocument document)
{
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
    document.Save(path);
}
