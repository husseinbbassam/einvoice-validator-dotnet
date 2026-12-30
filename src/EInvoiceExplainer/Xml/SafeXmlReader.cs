using System.Xml;
using System.Xml.Linq;

namespace EInvoiceExplainer.Xml;

/// <summary>Reads untrusted XML with DTDs, external entities, huge files and deep nesting switched off.</summary>
internal static class SafeXmlReader
{
    private static readonly RuleInfo Unreadable = new("EIV-XML", RuleGroup.Reading, Severity.Error,
        "The file is well-formed XML without a DTD and within the size and depth limits");

    private static readonly RuleInfo NotAnInvoice = new("EIV-ROOT", RuleGroup.Reading, Severity.Error,
        "The document is a UBL 2.1 Invoice or CreditNote");

    public static IReadOnlyList<RuleInfo> Rules { get; } = [Unreadable, NotAnInvoice];

    public static (UblDocument? Document, Finding? Failure) Read(Stream stream, ValidatorOptions options)
    {
        var bytes = ReadUpTo(stream, options.MaxBytes);
        if (bytes is null)
        {
            return Fail(Unreadable, 0, 0,
                $"The file is larger than the limit of {options.MaxBytes} bytes, so it was not read.",
                "Remove or shrink embedded attachments, or raise the size limit if you trust the source.");
        }

        try
        {
            // Depth is checked with a streaming pass first, so a hostile file never becomes an object tree.
            using (var reader = CreateReader(bytes))
            {
                while (reader.Read())
                {
                    if (reader.Depth > options.MaxDepth)
                    {
                        var info = (IXmlLineInfo)reader;
                        return Fail(Unreadable, info.LineNumber, info.LinePosition,
                            $"Elements are nested more than {options.MaxDepth} levels deep, which no real invoice needs.",
                            "Check where this file came from. It may be damaged or hostile.");
                    }
                }
            }

            using var loader = CreateReader(bytes);
            var root = XDocument.Load(loader, LoadOptions.SetLineInfo).Root!;

            if (root.Name != Ubl.Invoice && root.Name != Ubl.CreditNote)
            {
                IXmlLineInfo line = root;
                return Fail(NotAnInvoice, line.LineNumber, line.LinePosition,
                    $"The root element is {Text.Quote(root.Name.LocalName)} in namespace {Text.Quote(root.Name.NamespaceName)}, not a UBL 2.1 Invoice or CreditNote.",
                    "Pass a UBL 2.1 file. The other EN 16931 syntax, UN/CEFACT CII, is not supported.");
            }

            return (new UblDocument(root), null);
        }
        catch (XmlException e)
        {
            return Fail(Unreadable, e.LineNumber, e.LinePosition,
                $"The file cannot be read as safe, well-formed XML: {Text.Clean(e.Message, 300)}",
                "Fix the XML syntax at this position. DTDs (<!DOCTYPE ...>) are always refused because they can be used for attacks.");
        }
    }

    private static XmlReader CreateReader(byte[] bytes) => XmlReader.Create(new MemoryStream(bytes), new XmlReaderSettings
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
    });

    /// <summary>Returns null as soon as the stream turns out to be longer than the limit.</summary>
    private static byte[]? ReadUpTo(Stream stream, long maxBytes)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = stream.Read(chunk)) > 0)
        {
            if (buffer.Length + read > maxBytes)
                return null;
            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    private static (UblDocument?, Finding?) Fail(RuleInfo rule, int line, int column, string explanation, string hint) =>
        (null, new Finding(rule.Id, rule.Severity, "/", line, column, explanation, hint));
}
