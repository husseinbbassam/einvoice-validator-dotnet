# Rule coverage

Version 0.1 checks **186 rules** from EN 16931 and 5 checks of its own. It is compared with the official validation artefacts for UBL, release 1.3.17. Everything not listed as covered is **not checked**.

The descriptions are in this project's own words. The standard itself is the authority. BT and BG numbers are its names for fields and groups of fields.

## Covered

### Mandatory information (62)

| Rule | Severity | What is checked |
|---|---|---|
| BR-01 | error | The document has the specification identifier (BT-24) |
| BR-02 | error | The document has the invoice number (BT-1) |
| BR-03 | error | The document has the issue date (BT-2) |
| BR-04 | error | The document has a type code (BT-3) |
| BR-05 | error | The document has the invoice currency (BT-5) |
| BR-16 | error | The document has at least one line (BG-25) |
| BR-53 | error | When a separate VAT accounting currency (BT-6) is given, total VAT is also given in it (BT-111) |
| BR-CO-03 | error | A VAT point date (BT-7) and a VAT point date code (BT-8) are not used together |
| BR-29 | error | The invoicing period does not end before it starts (BT-73, BT-74) |
| BR-CO-19 | error | An invoicing period (BG-14) has a start date, an end date or a VAT point date code |
| BR-06 | error | The seller has a legal name (BT-27) |
| BR-07 | error | The buyer has a legal name (BT-44) |
| BR-08 | error | The seller has a postal address (BG-5) |
| BR-09 | error | The seller address has a country (BT-40) |
| BR-10 | error | The buyer has a postal address (BG-8) |
| BR-11 | error | The buyer address has a country (BT-55) |
| BR-17 | error | A payee (BG-10) is named and differs from the seller (BT-59) |
| BR-18 | error | A tax representative (BG-11) has a name (BT-62) |
| BR-19 | error | A tax representative has a postal address (BG-12) |
| BR-20 | error | The tax representative address has a country (BT-69) |
| BR-56 | error | A tax representative has a VAT number (BT-63) |
| BR-57 | error | A delivery address (BG-15) has a country (BT-80) |
| BR-62 | error | The seller's electronic address says which scheme it uses (BT-34) |
| BR-63 | error | The buyer's electronic address says which scheme it uses (BT-49) |
| BR-CO-26 | error | The seller can be identified by an identifier, a registration number or a VAT number (BT-29, BT-30, BT-31) |
| BR-21 | error | Each line has an identifier (BT-126) |
| BR-22 | error | Each line has a quantity (BT-129) |
| BR-23 | error | Each line quantity has a unit (BT-130) |
| BR-24 | error | Each line has a net amount (BT-131) |
| BR-25 | error | Each line has an item name (BT-153) |
| BR-26 | error | Each line has a net price (BT-146) |
| BR-27 | error | Net item prices are not negative (BT-146) |
| BR-28 | error | Gross item prices are not negative (BT-148) |
| BR-30 | error | A line period does not end before it starts (BT-134, BT-135) |
| BR-CO-20 | error | A line period (BG-26) has a start date or an end date |
| BR-54 | error | Each item attribute (BG-32) has a name and a value (BT-160, BT-161) |
| BR-64 | error | A standard item identifier says which scheme it uses (BT-157) |
| BR-65 | error | An item classification code says which list it comes from (BT-158) |
| BR-31 | error | Each document allowance has an amount (BT-92) |
| BR-32 | error | Each document allowance has a VAT category (BT-95) |
| BR-33 | error | Each document allowance has a reason or a reason code (BT-97, BT-98) |
| BR-CO-21 | error | Each document allowance has a reason or a reason code (BT-97, BT-98) |
| BR-36 | error | Each document charge has an amount (BT-99) |
| BR-37 | error | Each document charge has a VAT category (BT-102) |
| BR-38 | error | Each document charge has a reason or a reason code (BT-104, BT-105) |
| BR-CO-22 | error | Each document charge has a reason or a reason code (BT-104, BT-105) |
| BR-41 | error | Each line allowance has an amount (BT-136) |
| BR-42 | error | Each line allowance has a reason or a reason code (BT-139, BT-140) |
| BR-CO-23 | error | Each line allowance has a reason or a reason code (BT-139, BT-140) |
| BR-43 | error | Each line charge has an amount (BT-141) |
| BR-44 | error | Each line charge has a reason or a reason code (BT-144, BT-145) |
| BR-CO-24 | error | Each line charge has a reason or a reason code (BT-144, BT-145) |
| BR-49 | error | Payment instructions (BG-16) say how to pay (BT-81) |
| BR-50 | error | A credit transfer account (BG-17) has an account number (BT-84) |
| BR-51 | warning | Only part of a payment card number is shown (BT-87) |
| BR-52 | error | Each supporting document (BG-24) has a reference (BT-122) |
| BR-55 | error | Each reference to an earlier invoice (BG-3) has its number (BT-25) |
| BR-61 | error | Payment by credit transfer names the account to pay to (BT-84) |
| BR-12 | error | The totals include the sum of line net amounts (BT-106) |
| BR-13 | error | The totals include the total without VAT (BT-109) |
| BR-14 | error | The totals include the total with VAT (BT-112) |
| BR-15 | error | The totals include the amount due for payment (BT-115) |

### Totals and rounding (7)

| Rule | Severity | What is checked |
|---|---|---|
| BR-CO-10 | error | The sum of line net amounts (BT-106) equals the lines added up |
| BR-CO-11 | error | The allowance total (BT-107) equals the document allowances added up |
| BR-CO-12 | error | The charge total (BT-108) equals the document charges added up |
| BR-CO-13 | error | Total without VAT (BT-109) = line total - allowances + charges |
| BR-CO-14 | error | Total VAT (BT-110) equals the VAT breakdown added up |
| BR-CO-15 | error | Total with VAT (BT-112) = total without VAT + total VAT |
| BR-CO-16 | error | Amount due (BT-115) = total with VAT - prepaid amount + rounding |

### Decimals (21)

| Rule | Severity | What is checked |
|---|---|---|
| BR-DEC-01 | error | At most two decimals in document allowance amounts (BT-92) |
| BR-DEC-02 | error | At most two decimals in document allowance base amounts (BT-93) |
| BR-DEC-05 | error | At most two decimals in document charge amounts (BT-99) |
| BR-DEC-06 | error | At most two decimals in document charge base amounts (BT-100) |
| BR-DEC-09 | error | At most two decimals in the sum of line net amounts (BT-106) |
| BR-DEC-10 | error | At most two decimals in the allowance total (BT-107) |
| BR-DEC-11 | error | At most two decimals in the charge total (BT-108) |
| BR-DEC-12 | error | At most two decimals in the total without VAT (BT-109) |
| BR-DEC-13 | error | At most two decimals in total VAT in the invoice currency (BT-110) |
| BR-DEC-14 | error | At most two decimals in the total with VAT (BT-112) |
| BR-DEC-15 | error | At most two decimals in total VAT in the accounting currency (BT-111) |
| BR-DEC-16 | error | At most two decimals in the prepaid amount (BT-113) |
| BR-DEC-17 | error | At most two decimals in the rounding amount (BT-114) |
| BR-DEC-18 | error | At most two decimals in the amount due (BT-115) |
| BR-DEC-19 | error | At most two decimals in taxable amounts in the VAT breakdown (BT-116) |
| BR-DEC-20 | error | At most two decimals in VAT amounts in the VAT breakdown (BT-117) |
| BR-DEC-23 | error | At most two decimals in line net amounts (BT-131) |
| BR-DEC-24 | error | At most two decimals in line allowance amounts (BT-136) |
| BR-DEC-25 | error | At most two decimals in line allowance base amounts (BT-137) |
| BR-DEC-27 | error | At most two decimals in line charge amounts (BT-141) |
| BR-DEC-28 | error | At most two decimals in line charge base amounts (BT-142) |

### VAT breakdown (7)

| Rule | Severity | What is checked |
|---|---|---|
| BR-CO-04 | error | Each line has a VAT category (BT-151) |
| BR-CO-18 | error | The document has a VAT breakdown (BG-23) |
| BR-45 | error | Each VAT breakdown row has a taxable amount (BT-116) |
| BR-46 | error | Each VAT breakdown row has a VAT amount (BT-117) |
| BR-47 | error | Each VAT breakdown row has a VAT category (BT-118) |
| BR-48 | error | Each VAT breakdown row has a rate (BT-119), except when out of scope of VAT |
| BR-CO-17 | error | VAT per breakdown row = taxable amount x rate, with a tolerance of less than 1.00 |

### VAT categories (76)

| Rule | Severity | What is checked |
|---|---|---|
| BR-S-01 | error | Items that are standard rated (S) appear in the VAT breakdown |
| BR-S-02 | error | Lines that are standard rated (S) come with the right tax registration numbers |
| BR-S-03 | error | Document allowances that are standard rated (S) come with the right tax registration numbers |
| BR-S-04 | error | Document charges that are standard rated (S) come with the right tax registration numbers |
| BR-S-05 | error | Lines that are standard rated (S) have a rate above 0% |
| BR-S-06 | error | Document allowances that are standard rated (S) have a rate above 0% |
| BR-S-07 | error | Document charges that are standard rated (S) have a rate above 0% |
| BR-S-08 | error | The taxable amount for standard rated (S) equals the matching lines, allowances and charges |
| BR-S-09 | error | The VAT amount for standard rated (S) is taxable amount x rate |
| BR-S-10 | error | The breakdown row for standard rated (S) gives no exemption reason |
| BR-Z-01 | error | Items that are zero rated (Z) appear in the VAT breakdown |
| BR-Z-02 | error | Lines that are zero rated (Z) come with the right tax registration numbers |
| BR-Z-03 | error | Document allowances that are zero rated (Z) come with the right tax registration numbers |
| BR-Z-04 | error | Document charges that are zero rated (Z) come with the right tax registration numbers |
| BR-Z-05 | error | Lines that are zero rated (Z) have a rate of 0% |
| BR-Z-06 | error | Document allowances that are zero rated (Z) have a rate of 0% |
| BR-Z-07 | error | Document charges that are zero rated (Z) have a rate of 0% |
| BR-Z-08 | error | The taxable amount for zero rated (Z) equals the matching lines, allowances and charges |
| BR-Z-09 | error | The VAT amount for zero rated (Z) is zero |
| BR-Z-10 | error | The breakdown row for zero rated (Z) gives no exemption reason |
| BR-E-01 | error | Items that are exempt from VAT (E) appear in the VAT breakdown |
| BR-E-02 | error | Lines that are exempt from VAT (E) come with the right tax registration numbers |
| BR-E-03 | error | Document allowances that are exempt from VAT (E) come with the right tax registration numbers |
| BR-E-04 | error | Document charges that are exempt from VAT (E) come with the right tax registration numbers |
| BR-E-05 | error | Lines that are exempt from VAT (E) have a rate of 0% |
| BR-E-06 | error | Document allowances that are exempt from VAT (E) have a rate of 0% |
| BR-E-07 | error | Document charges that are exempt from VAT (E) have a rate of 0% |
| BR-E-08 | error | The taxable amount for exempt from VAT (E) equals the matching lines, allowances and charges |
| BR-E-09 | error | The VAT amount for exempt from VAT (E) is zero |
| BR-E-10 | error | The breakdown row for exempt from VAT (E) gives a reason for not charging VAT |
| BR-AE-01 | error | Items that are reverse charge (AE) appear in the VAT breakdown |
| BR-AE-02 | error | Lines that are reverse charge (AE) come with the right tax registration numbers |
| BR-AE-03 | error | Document allowances that are reverse charge (AE) come with the right tax registration numbers |
| BR-AE-04 | error | Document charges that are reverse charge (AE) come with the right tax registration numbers |
| BR-AE-05 | error | Lines that are reverse charge (AE) have a rate of 0% |
| BR-AE-06 | error | Document allowances that are reverse charge (AE) have a rate of 0% |
| BR-AE-07 | error | Document charges that are reverse charge (AE) have a rate of 0% |
| BR-AE-08 | error | The taxable amount for reverse charge (AE) equals the matching lines, allowances and charges |
| BR-AE-09 | error | The VAT amount for reverse charge (AE) is zero |
| BR-AE-10 | error | The breakdown row for reverse charge (AE) gives a reason for not charging VAT |
| BR-IC-01 | error | Items that are intra-community supply (K) appear in the VAT breakdown |
| BR-IC-02 | error | Lines that are intra-community supply (K) come with the right tax registration numbers |
| BR-IC-03 | error | Document allowances that are intra-community supply (K) come with the right tax registration numbers |
| BR-IC-04 | error | Document charges that are intra-community supply (K) come with the right tax registration numbers |
| BR-IC-05 | error | Lines that are intra-community supply (K) have a rate of 0% |
| BR-IC-06 | error | Document allowances that are intra-community supply (K) have a rate of 0% |
| BR-IC-07 | error | Document charges that are intra-community supply (K) have a rate of 0% |
| BR-IC-08 | error | The taxable amount for intra-community supply (K) equals the matching lines, allowances and charges |
| BR-IC-09 | error | The VAT amount for intra-community supply (K) is zero |
| BR-IC-10 | error | The breakdown row for intra-community supply (K) gives a reason for not charging VAT |
| BR-G-01 | error | Items that are export outside the EU (G) appear in the VAT breakdown |
| BR-G-02 | error | Lines that are export outside the EU (G) come with the right tax registration numbers |
| BR-G-03 | error | Document allowances that are export outside the EU (G) come with the right tax registration numbers |
| BR-G-04 | error | Document charges that are export outside the EU (G) come with the right tax registration numbers |
| BR-G-05 | error | Lines that are export outside the EU (G) have a rate of 0% |
| BR-G-06 | error | Document allowances that are export outside the EU (G) have a rate of 0% |
| BR-G-07 | error | Document charges that are export outside the EU (G) have a rate of 0% |
| BR-G-08 | error | The taxable amount for export outside the EU (G) equals the matching lines, allowances and charges |
| BR-G-09 | error | The VAT amount for export outside the EU (G) is zero |
| BR-G-10 | error | The breakdown row for export outside the EU (G) gives a reason for not charging VAT |
| BR-O-01 | error | Items that are not subject to VAT (O) appear in the VAT breakdown |
| BR-O-02 | error | Lines that are not subject to VAT (O) come with the right tax registration numbers |
| BR-O-03 | error | Document allowances that are not subject to VAT (O) come with the right tax registration numbers |
| BR-O-04 | error | Document charges that are not subject to VAT (O) come with the right tax registration numbers |
| BR-O-05 | error | Lines that are not subject to VAT (O) have no rate at all |
| BR-O-06 | error | Document allowances that are not subject to VAT (O) have no rate at all |
| BR-O-07 | error | Document charges that are not subject to VAT (O) have no rate at all |
| BR-O-08 | error | The taxable amount for not subject to VAT (O) equals the matching lines, allowances and charges |
| BR-O-09 | error | The VAT amount for not subject to VAT (O) is zero |
| BR-O-10 | error | The breakdown row for not subject to VAT (O) gives a reason for not charging VAT |
| BR-IC-11 | error | An intra-community supply (K) has a delivery date or an invoicing period (BT-72, BG-14) |
| BR-IC-12 | error | An intra-community supply (K) names the country of delivery (BT-80) |
| BR-O-11 | error | When the invoice is not subject to VAT (O), no VAT breakdown row uses another VAT category |
| BR-O-12 | error | When the invoice is not subject to VAT (O), no line uses another VAT category |
| BR-O-13 | error | When the invoice is not subject to VAT (O), no document allowance uses another VAT category |
| BR-O-14 | error | When the invoice is not subject to VAT (O), no document charge uses another VAT category |

### Code lists (13)

| Rule | Severity | What is checked |
|---|---|---|
| BR-CO-09 | error | VAT numbers start with a country prefix (BT-31, BT-48, BT-63) |
| BR-CL-01 | error | The document type code (BT-3) is allowed for this kind of document (UNTDID 1001) |
| BR-CL-03 | error | Every amount has a valid currency code (ISO 4217) |
| BR-CL-04 | error | The invoice currency (BT-5) is valid (ISO 4217) |
| BR-CL-05 | error | The VAT accounting currency (BT-6) is valid (ISO 4217) |
| BR-CL-06 | error | The VAT point date code (BT-8) is valid (UNTDID 2005) |
| BR-CL-14 | error | Country codes are valid (ISO 3166-1) |
| BR-CL-15 | error | The country of origin (BT-159) is valid (ISO 3166-1) |
| BR-CL-16 | error | The payment means code (BT-81) is valid (UNTDID 4461) |
| BR-CL-17 | error | VAT category codes in the breakdown, allowances and charges are valid (UNTDID 5305) |
| BR-CL-18 | error | VAT category codes on lines are valid (UNTDID 5305) |
| BR-CL-19 | error | Allowance reason codes are valid (UNTDID 5189) |
| BR-CL-20 | error | Charge reason codes are valid (UNTDID 7161) |

### This tool's own checks (5)

| Rule | Severity | What is checked |
|---|---|---|
| EIV-XML | error | The file is well-formed XML without a DTD and within the size and depth limits |
| EIV-ROOT | error | The document is a UBL 2.1 Invoice or CreditNote |
| EIV-NUM | error | Amounts, quantities and percentages are plain decimal numbers in a supported range |
| EIV-DATE | error | Dates are real calendar dates written as YYYY-MM-DD |
| EIV-IND | error | Each allowance or charge says which of the two it is |

## Not covered

The official UBL file has 796 more rule IDs than this library covers.

| Rules | Count | What they are about | Why not in 0.1 |
|---|---|---|---|
| UBL-CR-* | 678 | Warnings about UBL elements that EN 16931 does not use | Little value for finding mistakes, and a lot of noise |
| UBL-SR-* | 57 | Elements that may appear only once | Mostly catches what an XML Schema check also catches |
| UBL-DT-* | 24 | Attributes that should not be used, and data types | Same reason |
| BR-IG-*, BR-IP-* | 20 | VAT categories L (Canary Islands) and M (Ceuta and Melilla) | Regional taxes, planned as data rows in `VatCategoryRules` |
| BR-B-* | 2 | Italian split payment | One country only |
| BR-CL-07, 08, 10, 11, 13, 21 to 26 | 11 | Identifier schemes, units of measure, VATEX codes, attachment types, note subjects | Long lists that change often |
| BR-CO-05 to BR-CO-08 | 4 | Reason text and reason code mean the same thing | The official test always passes, because software cannot decide this |

Also not checked:

- **XML Schema.** Wrong element order, unknown elements and repeated elements are not reported.
- **National and network rules** such as XRechnung or Peppol BIS Billing.
- **The CII syntax**, the other XML format allowed by EN 16931.
- **Whether data is true**, for example whether a VAT number exists.

## Where results differ from the official artefacts

See [comparison.md](comparison.md) for the measurements. The known differences are deliberate:

1. **Follow-up errors are left out.** If an amount is missing, the official file reports the missing amount and also every calculation that needs it. This library reports only the missing amount.
2. **BR-DEC-13 and BR-DEC-15 work here.** In release 1.3.17 their official tests look for the currency code inside the amount element, where it never is, so they never fail.
3. **No totals at all** (`cac:LegalMonetaryTotal` missing) is reported here as BR-12 to BR-15. The official file attaches those rules to the missing element, so they do not run, and BR-CO-15 fails instead.
4. **Greek VAT numbers starting with `EL` are accepted** by BR-CO-09. The prefix list in release 1.3.17 does not contain `EL`, although that is the prefix Greece uses for VAT.
5. **Empty elements count as missing.** The official file accepts an empty element for some mandatory fields.
6. **VAT rates between 0% and 0.5%** are calculated normally in BR-CO-17. The official test rounds the rate to 0 first.
