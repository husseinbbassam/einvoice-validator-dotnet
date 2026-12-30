# Contributing

Bug reports, clearer explanations and new rules are welcome. Please never attach a real invoice to an issue. Replace names, numbers and bank details first.

## Build and test

You need the .NET 10 SDK.

```sh
git clone https://github.com/husseinbbassam/einvoice-validator-dotnet.git
cd einvoice-validator-dotnet
dotnet build
dotnet test
```

On Windows, clone into a short path such as `C:\src`. Very deep folders run into the 260-character path limit.

## Add a rule

Say you want to add a rule that the invoice has a note.

**1. Find out what the rule does.** Look up its ID in the standard or in the [official artefacts](https://github.com/ConnectingEurope/eInvoicing-EN16931). Do not copy their text. The standard is copyrighted, and the artefacts have a different licence (EUPL).

**2. Add the rule** to the matching class in `src/EInvoiceExplainer/Rules`:

```csharp
new("BR-XX", RuleGroup.MandatoryFields, "The document has a note (BT-22)", d =>
    When(!d.Root.Has("cbc:Note"), () => new(d.Root,
        "The document has no note.",
        "Add cbc:Note with the text."))),
```

The lambda gets the document and returns one `Problem` per mistake:

- **Where:** the element at fault, or its parent if the element is missing.
- **Explanation:** what is wrong, in plain words. Include values from the invoice, and pass text values through `Text.Quote`, which makes them safe to print.
- **Hint:** what to change, with the element name.

If a value the rule needs is missing or unreadable, return nothing. Another rule reports that.

**3. Add a test case** in `tests/EInvoiceExplainer.Tests/RuleCases.cs`. Start from a valid invoice and break one thing:

```csharp
Full("BR-XX", "missing", d => d.Remove("cbc:Note")),
```

If the same mistake breaks other rules as well, add their IDs at the end. The case runs as an invoice and as a credit note. If the valid test invoices do not have the element yet, add it in `TestInvoices.cs`.

**4. Add a row** to `docs/rule-coverage.md`.

**5. Compare with the official file**, as described in [docs/comparison.md](docs/comparison.md#repeat-it). If the results differ, fix the rule or explain the difference in `docs/rule-coverage.md`.

Tests fail if a rule has no case or no row in the coverage table.

## Update to a new official release

Run the comparison with the new version. It lists code list changes and rule differences. Then update `CodeLists.cs`, the version in `EInvoiceValidator.ReferenceArtefacts`, and the two documents in `docs`.
