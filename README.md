# einvoice-validator-dotnet

[![CI](https://github.com/husseinbbassam/einvoice-validator-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/husseinbbassam/einvoice-validator-dotnet/actions/workflows/ci.yml)
[![Licence: MIT](https://img.shields.io/badge/licence-MIT-blue.svg)](https://github.com/husseinbbassam/einvoice-validator-dotnet/blob/main/LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4.svg)](https://dotnet.microsoft.com/download/dotnet/10.0)

Finds mistakes in EU e-invoices and explains them in plain language, using the numbers from your invoice.

A free .NET library (`EInvoiceExplainer`) and command-line tool (`einvoice-explain`) for **UBL 2.1** invoices and credit notes. It checks [186 rules](https://github.com/husseinbbassam/einvoice-validator-dotnet/blob/main/docs/rule-coverage.md) of the European standard **EN 16931**: mandatory fields, totals and rounding, VAT and code lists.

```console
$ einvoice-explain samples/invalid/wrong-totals.xml
samples/invalid/wrong-totals.xml: 3 error(s), 0 warning(s)

  error BR-CO-10 at line 161: /Invoice/cac:LegalMonetaryTotal/cbc:LineExtensionAmount
    Problem: LineExtensionAmount is 1060.05, but the net amounts of the 2 line(s) add up to 1060.50. Difference: -0.45.
    Fix:     Correct the total or the line that is wrong. Line amounts must be without VAT, and document-level allowances and charges do not belong in this sum.
...
```

> [!IMPORTANT]
> This is not a full validator. A clean result means that none of the listed rules failed. It does not prove that an invoice complies with EN 16931 or that a receiver will accept it.

## When to use it

- You create invoices in your own software and want to know *why* one is wrong, not only which rule failed.
- You want a quick check in tests or CI, without Java or network access.

If you need every official rule, or XRechnung or Peppol, use a validator that runs the official rule files. The [design notes](https://github.com/husseinbbassam/einvoice-validator-dotnet/blob/main/docs/design-notes.md#1-what-already-exists-and-what-this-project-adds) list some .NET options. The two work well together.

## Quick start

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). The packages are not on NuGet yet, so build them locally:

```sh
git clone https://github.com/husseinbbassam/einvoice-validator-dotnet.git
cd einvoice-validator-dotnet
dotnet pack -c Release
dotnet tool install --global EInvoiceExplainer.Cli --add-source ./artifacts --version 0.1.0
einvoice-explain samples
```

Or run it without installing:

```sh
dotnet run --project src/EInvoiceExplainer.Cli -- samples
```

### Command line

```text
einvoice-explain <file or folder>... [options]

--format text|json       Output format (default: text)
--fail-on error|warning  Lowest severity that gives exit code 1 (default: error)
--max-size <MB>          Largest accepted file in megabytes (default: 20)
--list-rules             List every rule that is checked
```

| Exit code | Meaning |
|---|---|
| 0 | No problems |
| 1 | At least one invoice has a problem |
| 2 | Could not run, for example because a path is wrong or a folder has no XML files |

### Library

```csharp
using EInvoiceExplainer;

var result = new EInvoiceValidator().ValidateFile("invoice.xml");

foreach (var finding in result.Findings)
{
    Console.WriteLine($"{finding.RuleId} at line {finding.Line}: {finding.Explanation}");
    Console.WriteLine($"  {finding.Hint}");
}
```

`Validate(Stream)` works the same way. An unreadable file gives a finding, not an exception. The library has no dependencies.

## How well it is tested

Every rule has at least one test with a broken invoice and a broken credit note. The library was also compared with the official validation artefacts, release 1.3.17:

- All 947 expectations in the official unit tests for the shared rules are met.
- All 48 official example files are clean in both.
- In 654 test invoices with one element removed, both agree every time on whether the invoice is clean.

The individual messages differ in known cases, mostly because this library leaves out follow-up errors. See the [comparison](https://github.com/husseinbbassam/einvoice-validator-dotnet/blob/main/docs/comparison.md) for all numbers and its limits.

## Limitations

- UBL only. The CII format, and PDF invoices such as ZUGFeRD and Factur-X, are not supported.
- No XML Schema check. Wrong element order, unknown elements and repeated elements are not reported.
- No national or network rules (XRechnung, Peppol and others).
- VAT categories L, M and B are recognised as codes, but their own rules are not checked.
- Messages are in English only.

See [rule-coverage.md](https://github.com/husseinbbassam/einvoice-validator-dotnet/blob/main/docs/rule-coverage.md) for the full table of what is and is not checked.

## More

- [Design notes](https://github.com/husseinbbassam/einvoice-validator-dotnet/blob/main/docs/design-notes.md): the main decisions and their costs
- [Contributing](https://github.com/husseinbbassam/einvoice-validator-dotnet/blob/main/CONTRIBUTING.md): how to add a rule

## Licence

[MIT](https://github.com/husseinbbassam/einvoice-validator-dotnet/blob/main/LICENSE). Everything here is free to use, with no paid services, accounts or API keys. The official artefacts are licensed under the EUPL 1.2 and are not part of this repository. This project is not affiliated with CEN or the European Commission.
