# Comparison with the official artefacts

The library was run next to the official EN 16931 validation artefacts for UBL, **release 1.3.17** (published 2026-10-12), on the same documents. The comparison covers the 186 rule IDs both have.

## Reading the results

- **Official unit tests** are small XML fragments with the expected result for one rule. All 947 expectations that concern shared rules are met.
- **Official example files** are complete invoices, and all are clean. They show that the library raises no false alarms on them. They say nothing about finding mistakes.
- **Own test invoices** contain at least one broken document per rule, as an invoice and as a credit note.
- **Every element removed in turn** looks for differences nobody thought of.

Almost all "only official" rows are follow-up errors: an amount is missing, both report it, and the official file also reports each calculation that needed it. The clean or not clean verdict is the same for every document in that table. The remaining differences are explained in [rule-coverage.md](rule-coverage.md#where-results-differ-from-the-official-artefacts).

In the first table the verdict differs for 8 documents. Four have a third decimal that only this library reports (BR-DEC-13, BR-DEC-15). The other four contain an unusable number, which this library reports under its own ID EIV-NUM. That ID is not part of the comparison.

## Limits of this comparison

The official file is evaluated by `tools/CompareWithOfficial`, which reads the Schematron rules as data and evaluates them with the XPath2 package. It is not a certified Schematron processor. That it meets all 947 official expectations is good evidence that it evaluates these rules correctly, but not proof. The published XSLT was not run, and the results were not compared with an official online validator.

## Repeat it

```sh
git clone --depth 1 --branch validation-1.3.17 https://github.com/ConnectingEurope/eInvoicing-EN16931 official
dotnet run --project tools/CompareWithOfficial -- official
```

The `official` folder is ignored by git. Those files are under the EUPL 1.2 and are not part of this repository.

# Output

Rules in this library that the official file also has: 186 of 186.

## Own test invoices and credit notes

438 documents. Identical result for all 186 rules: 408. Same clean or not clean verdict: 430. Clean according to both: 24.

| Rule | Reported by | Documents | Examples |
|---|---|---|---|
| BR-CO-16 | official: test raises an error | 2 | invoice EIV-NUM comma as decimal separator, credit note EIV-NUM comma as decimal separator |
| BR-27 | only official | 2 | invoice BR-26 missing, credit note BR-26 missing |
| BR-CO-10 | only official | 4 | invoice BR-24 missing, credit note BR-24 missing, invoice BR-12 missing |
| BR-CO-11 | only official | 2 | invoice BR-31 missing, credit note BR-31 missing |
| BR-CO-12 | only official | 2 | invoice BR-36 missing, credit note BR-36 missing |
| BR-CO-13 | only official | 4 | invoice BR-12 missing, credit note BR-12 missing, invoice BR-13 missing |
| BR-CO-14 | only official | 2 | invoice BR-46 missing, credit note BR-46 missing |
| BR-CO-15 | only official | 4 | invoice BR-13 missing, credit note BR-13 missing, invoice BR-14 missing |
| BR-CO-16 | only official | 4 | invoice BR-14 missing, credit note BR-14 missing, invoice BR-15 missing |
| BR-CO-17 | only official | 6 | invoice BR-45 missing, credit note BR-45 missing, invoice BR-46 missing |
| BR-S-08 | only official | 10 | invoice EIV-NUM absurd percentage, credit note EIV-NUM absurd percentage, invoice BR-24 missing |
| BR-S-09 | only official | 6 | invoice BR-45 missing, credit note BR-45 missing, invoice BR-46 missing |
| BR-DEC-13 | only this library | 2 | invoice BR-DEC-13 three decimals, credit note BR-DEC-13 three decimals |
| BR-DEC-15 | only this library | 2 | invoice BR-DEC-15 three decimals, credit note BR-DEC-15 three decimals |

## Valid test invoices with every element removed in turn

654 documents. Identical result for all 186 rules: 547. Same clean or not clean verdict: 654. Clean according to both: 87.

| Rule | Reported by | Documents | Examples |
|---|---|---|---|
| BR-27 | only official | 16 | 2026-0042 without InvoiceLine/Price, 2026-0042 without Price/PriceAmount, 2026-0042 without InvoiceLine/Price |
| BR-48 | only official | 14 | 2026-0042 without TaxCategory/TaxScheme, 2026-0042 without TaxScheme/ID, 2026-0042 without TaxCategory/TaxScheme |
| BR-AE-08 | only official | 4 | 2026-AE without AllowanceCharge/Amount, 2026-AE without AllowanceCharge/Amount, 2026-AE without TaxSubtotal/TaxableAmount |
| BR-AE-09 | only official | 1 | 2026-AE without TaxSubtotal/TaxAmount |
| BR-CO-10 | only official | 15 | 2026-0042 without LegalMonetaryTotal/LineExtensionAmount, 2026-0042 without InvoiceLine/LineExtensionAmount, 2026-0042 without InvoiceLine/LineExtensionAmount |
| BR-CO-11 | only official | 7 | 2026-0042 without AllowanceCharge/Amount, 2026-Z without AllowanceCharge/Amount, 2026-E without AllowanceCharge/Amount |
| BR-CO-12 | only official | 7 | 2026-0042 without AllowanceCharge/Amount, 2026-Z without AllowanceCharge/Amount, 2026-E without AllowanceCharge/Amount |
| BR-CO-13 | only official | 14 | 2026-0042 without LegalMonetaryTotal/LineExtensionAmount, 2026-0042 without LegalMonetaryTotal/TaxExclusiveAmount, 2026-Z without LegalMonetaryTotal/LineExtensionAmount |
| BR-CO-14 | only official | 9 | 2026-0042 without TaxTotal/TaxAmount, 2026-0042 without TaxSubtotal/TaxAmount, 2026-0042 without TaxSubtotal/TaxAmount |
| BR-CO-15 | only official | 21 | 2026-0042 without Invoice/LegalMonetaryTotal, 2026-0042 without LegalMonetaryTotal/TaxExclusiveAmount, 2026-0042 without LegalMonetaryTotal/TaxInclusiveAmount |
| BR-CO-16 | only official | 14 | 2026-0042 without LegalMonetaryTotal/TaxInclusiveAmount, 2026-0042 without LegalMonetaryTotal/PayableAmount, 2026-Z without LegalMonetaryTotal/TaxInclusiveAmount |
| BR-CO-17 | only official | 18 | 2026-0042 without TaxSubtotal/TaxableAmount, 2026-0042 without TaxSubtotal/TaxAmount, 2026-0042 without TaxSubtotal/TaxCategory |
| BR-CO-26 | only official | 7 | 2026-0042 without AccountingSupplierParty/Party, 2026-Z without AccountingSupplierParty/Party, 2026-E without AccountingSupplierParty/Party |
| BR-E-08 | only official | 4 | 2026-E without AllowanceCharge/Amount, 2026-E without AllowanceCharge/Amount, 2026-E without TaxSubtotal/TaxableAmount |
| BR-E-09 | only official | 1 | 2026-E without TaxSubtotal/TaxAmount |
| BR-G-08 | only official | 4 | 2026-G without AllowanceCharge/Amount, 2026-G without AllowanceCharge/Amount, 2026-G without TaxSubtotal/TaxableAmount |
| BR-G-09 | only official | 1 | 2026-G without TaxSubtotal/TaxAmount |
| BR-IC-08 | only official | 4 | 2026-K without AllowanceCharge/Amount, 2026-K without AllowanceCharge/Amount, 2026-K without TaxSubtotal/TaxableAmount |
| BR-IC-09 | only official | 1 | 2026-K without TaxSubtotal/TaxAmount |
| BR-O-08 | only official | 4 | 2026-O without AllowanceCharge/Amount, 2026-O without AllowanceCharge/Amount, 2026-O without TaxSubtotal/TaxableAmount |
| BR-O-09 | only official | 1 | 2026-O without TaxSubtotal/TaxAmount |
| BR-O-12 | only official | 1 | 2026-O without ClassifiedTaxCategory/ID |
| BR-O-13 | only official | 1 | 2026-O without TaxCategory/ID |
| BR-O-14 | only official | 1 | 2026-O without TaxCategory/ID |
| BR-S-08 | only official | 6 | 2026-0042 without AllowanceCharge/Amount, 2026-0042 without AllowanceCharge/Amount, 2026-0042 without TaxSubtotal/TaxableAmount |
| BR-S-09 | only official | 6 | 2026-0042 without TaxSubtotal/TaxableAmount, 2026-0042 without TaxSubtotal/TaxAmount, 2026-0042 without TaxCategory/Percent |
| BR-Z-08 | only official | 4 | 2026-Z without AllowanceCharge/Amount, 2026-Z without AllowanceCharge/Amount, 2026-Z without TaxSubtotal/TaxableAmount |
| BR-Z-09 | only official | 1 | 2026-Z without TaxSubtotal/TaxAmount |
| BR-12 | only this library | 7 | 2026-0042 without Invoice/LegalMonetaryTotal, 2026-Z without Invoice/LegalMonetaryTotal, 2026-E without Invoice/LegalMonetaryTotal |
| BR-13 | only this library | 7 | 2026-0042 without Invoice/LegalMonetaryTotal, 2026-Z without Invoice/LegalMonetaryTotal, 2026-E without Invoice/LegalMonetaryTotal |
| BR-14 | only this library | 7 | 2026-0042 without Invoice/LegalMonetaryTotal, 2026-Z without Invoice/LegalMonetaryTotal, 2026-E without Invoice/LegalMonetaryTotal |
| BR-15 | only this library | 7 | 2026-0042 without Invoice/LegalMonetaryTotal, 2026-Z without Invoice/LegalMonetaryTotal, 2026-E without Invoice/LegalMonetaryTotal |

## Official example files

48 documents. Identical result for all 186 rules: 48. Same clean or not clean verdict: 48. Clean according to both: 48.


## Official unit tests

947 expectations for 164 shared rules. This library agrees with 947. The comparison tool's evaluation of the official file agrees with 947.


## Code lists

- BR-CL-01: 50 codes, identical
- BR-CL-01: 13 codes, identical
- BR-CL-03: 178 codes, identical
- BR-CL-04: 178 codes, identical
- BR-CL-05: 178 codes, identical
- BR-CL-06: 3 codes, identical
- BR-CL-14: 251 codes, identical
- BR-CL-15: 251 codes, identical
- BR-CL-16: 84 codes, identical
- BR-CL-17: 10 codes, identical
- BR-CL-18: 10 codes, identical
- BR-CL-19: 19 codes, identical
- BR-CL-20: 178 codes, identical

## Official rules not covered: 796

- BR-B (2): BR-B-01, BR-B-02
- BR-CL (11): BR-CL-07, BR-CL-08, BR-CL-10, BR-CL-11, BR-CL-13, BR-CL-21, BR-CL-22, BR-CL-23, BR-CL-24, BR-CL-25, BR-CL-26
- BR-CO (4): BR-CO-05, BR-CO-06, BR-CO-07, BR-CO-08
- BR-IG (10): BR-IG-01, BR-IG-02, BR-IG-03, BR-IG-04, BR-IG-05, BR-IG-06, BR-IG-07, BR-IG-08, BR-IG-09, BR-IG-10
- BR-IP (10): BR-IP-01, BR-IP-02, BR-IP-03, BR-IP-04, BR-IP-05, BR-IP-06, BR-IP-07, BR-IP-08, BR-IP-09, BR-IP-10
- UBL-CR (678): UBL-CR-001, UBL-CR-002, UBL-CR-003, ...
- UBL-DT (24): UBL-DT-01, UBL-DT-06, UBL-DT-07, UBL-DT-08, UBL-DT-09, UBL-DT-10, UBL-DT-11, UBL-DT-12, UBL-DT-13, UBL-DT-14, UBL-DT-15, UBL-DT-16, UBL-DT-17, UBL-DT-18, UBL-DT-19, UBL-DT-20, UBL-DT-21, UBL-DT-22, UBL-DT-23, UBL-DT-24, UBL-DT-25, UBL-DT-26, UBL-DT-27, UBL-DT-28
- UBL-SR (57): UBL-SR-01, UBL-SR-02, UBL-SR-03, ...
