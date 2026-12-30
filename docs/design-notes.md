# Design notes

Why the project looks the way it does. Each section gives the decision, the reason, and what it costs.

## 1. What already exists, and what this project adds

Checked on 30 December 2026, from NuGet metadata and project READMEs. The packages were not tested.

| Package | Licence | What it offers |
|---|---|---|
| International.EInvoicing | MIT | Reads, writes and validates several formats, and runs the official Schematron rules |
| Raitung.Validation | Apache-2.0 | XML Schema and Schematron validation without other dependencies |
| Mdturin.InvoiceLint | Apache-2.0 | German XRechnung, using the official German rule files |
| EInvoice.Validation | AGPL-3.0 | XRechnung, ZUGFeRD and Peppol with official rules |
| EInvoice.Diagnostics | MIT | Looks up an explanation in English or German for a rule ID from another validator |
| En16931Sharp | MIT | EN 16931 and Peppol rules for UBL |

So "a .NET validator for EN 16931" is not missing. If you need every official rule, use a package that runs the official files.

What remains is the step after "BR-CO-15 failed". Official messages state the rule. They do not say which number in *this* invoice is wrong. EInvoice.Diagnostics explains rules, but works from a rule ID, so it cannot show the calculation. This project therefore does one thing: **find a mistake and explain it with the values from the invoice**, for example "PayableAmount is 1231.84, but total with VAT 1231.84 - prepaid 231.80 + rounding -0.04 = 1000.00".

That goal also explains why the rules are written in C# instead of running the official file. A Schematron rule returns only true or false. To say what the sum should have been, the code must do the sum itself.

**Cost:** the rules must be maintained by hand, and only part of the standard is covered. The comparison tool (section 7) keeps that honest.

## 2. A clear subset instead of a vague promise

The library covers 186 official rule IDs, all listed in [rule-coverage.md](rule-coverage.md) together with what is missing. A test fails if a rule is not in that table. The report always says that a clean result is not proof of compliance.

The subset is the part where a mistake usually comes from the sender's own software: missing fields, wrong sums, wrong VAT logic and wrong codes.

## 3. Rules are data plus a small function

A rule is an ID, a title and a function that returns the problems it finds. There is one list, `RuleCatalog`, and no base classes, reflection or dependency injection. Adding a rule means adding one entry and one test case.

The VAT rules show why this helps. The standard repeats the same ten rules for each VAT category. `VatCategoryRules` has one table with a row per category (which rate is allowed, which tax numbers are needed, whether a reason is required) and writes the ten rules once. That gives 70 rules from 7 rows.

**Cost:** a reader looking for "BR-AE-05" does not find that text in the code, only the pattern that builds it.

## 4. Rules read the XML directly

There is no `Invoice` class with typed properties. Rules read from the XML through small path helpers such as `line.NumberAt("cbc:LineExtensionAmount")`.

A typed model is nicer for *using* an invoice. For *checking* one it loses what matters: whether a value was missing, empty or unreadable, and on which line it was. `UblDocument` only collects parts that many rules need, such as lines and allowances.

**Cost:** paths are strings, so a typing mistake is found by tests and not by the compiler. That is why every rule must have a failing test case.

## 5. Decimal arithmetic, and rounding like the official rules

All amounts are `decimal`. With `double`, ten lines of 0.10 add up to 0.9999999999999999, which would report an error that does not exist.

Rounding follows the official rules: to two decimals, halves upwards. `Math.Round` in .NET rounds halves to the nearest even number by default, so 0.125 becomes 0.12 instead of 0.13. That would produce false errors of one cent.

The official rules accept a VAT amount that is less than 1.00 off (BR-CO-17, BR-S-09), and also a standard-rate taxable amount less than 1.00 off (BR-S-08). The library uses the same tolerance. A stricter check would reject invoices that every official validator accepts. All other sums must match to the cent.

`decimal` has limits too. Numbers with more than 28 digits would be rounded silently and very large ones can overflow. Such values are reported as EIV-NUM instead of being calculated with.

## 6. One mistake, one message

If a line amount is missing, the total cannot be checked. The official file reports the missing amount and also every calculation that depends on it. The library reports the missing amount only, and skips those calculations.

The invoice still fails, so the verdict stays the same. Nothing is skipped silently: a missing input has its own BR rule, and an unreadable one is reported as EIV-NUM or EIV-DATE.

There is one exception. The standard states some requirements twice, for example BR-33 and BR-CO-21. Both IDs are reported, so that results can be matched with other validators.

## 7. How correctness is checked

1. **Own tests.** Each rule has at least one invoice with one deliberate mistake, tested as an invoice and as a credit note. The test lists *all* rules that must fire, so a rule that fires too often fails as well.
2. **Comparison with the official artefacts.** `tools/CompareWithOfficial` runs both on the same documents and prints the differences. Results are in [comparison.md](comparison.md).

The official rules need XPath 2.0, which .NET does not have. The tool evaluates them with the XPath2 package (MS-PL licence). Only the tool uses it. The library and the CLI have no dependencies.

The comparison also found two oddities in the official file (BR-DEC-13 and BR-DEC-15 never fail, and the Greek prefix `EL` is missing). They are described in the coverage document.

## 8. Invoices are untrusted input

Invoices arrive by email and upload, so a hostile file must do no harm:

- DTDs are refused and the resolver is off. This blocks reading local files through external entities (XXE) and "billion laughs" expansion.
- Size (20 MB by default) and nesting depth (64) are limited, and depth is checked before the document is built in memory.
- Sums and element positions are calculated once per document. A file with thousands of lines takes seconds, not hours.
- Quoted values are shortened and control characters are removed, so an invoice cannot send escape codes to a terminal or fake lines in a CI log.
- A payment card number is never repeated in a message, because reports end up in logs.

## 9. Command line for CI

Exit code 0 means no problems, 1 means problems were found, and 2 means the check could not run. Keeping 1 and 2 apart lets a pipeline tell a bad invoice from a wrong path. A folder without XML files gives 2, because otherwise a typing mistake in a path would look like success.

The JSON has a `schemaVersion`, so that scripts can detect a future change. Arguments are parsed by hand. With three options, a library would add more than it saves.

## 10. Licences

- **This code:** MIT.
- **The standard:** its text is copyrighted. All titles, explanations and hints are written for this project, and rules are referred to by ID.
- **Official artefacts:** EUPL 1.2. They were read to learn how each rule behaves, and are used for comparison. No rule text, expression, test or example file is included here.
- **Code lists:** the values in `CodeLists.cs` (such as EUR or 380) were taken from the official file. They come from ISO and UN lists. The project treats individual code values as facts, not as protected text. This is a judgement by the author, not legal advice.
- **Samples and test invoices:** written for this project with fictional data.

- **Packages:** the library and the CLI use none. Tests use xunit.v3 4.0.4 (Apache-2.0) with Microsoft's test platform (MIT), and the comparison tool uses XPath2 1.1.5 (MS-PL). All are free, and their own dependencies are MIT or Apache-2.0.

## 11. Target framework

.NET 10 is the newest long-term support release. Supporting older versions would add work without a known user who needs it.
