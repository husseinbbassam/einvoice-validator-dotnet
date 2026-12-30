using System.Xml.Linq;
using EInvoiceExplainer.Xml;
using static EInvoiceExplainer.Rules.Rule;

namespace EInvoiceExplainer.Rules;

/// <summary>Seller, buyer, payee, tax representative and delivery address.</summary>
internal static class PartyRules
{
    private const string LegalName = "cac:PartyLegalEntity/cbc:RegistrationName";
    private const string Country = "cac:Country/cbc:IdentificationCode";
    private const string CountryHint = "Add cac:Country/cbc:IdentificationCode with a two-letter ISO 3166-1 code such as SI or DE.";

    public static IReadOnlyList<Rule> All { get; } =
    [
        new("BR-06", RuleGroup.MandatoryFields, "The seller has a legal name (BT-27)", d => MissingName(d, d.Seller, "seller", "cac:AccountingSupplierParty")),
        new("BR-07", RuleGroup.MandatoryFields, "The buyer has a legal name (BT-44)", d => MissingName(d, d.Buyer, "buyer", "cac:AccountingCustomerParty")),
        new("BR-08", RuleGroup.MandatoryFields, "The seller has a postal address (BG-5)", d => MissingAddress(d, d.Seller, "seller", "cac:AccountingSupplierParty")),
        new("BR-09", RuleGroup.MandatoryFields, "The seller address has a country (BT-40)", d => MissingCountry(d.Seller?.At("cac:PostalAddress"), "seller")),
        new("BR-10", RuleGroup.MandatoryFields, "The buyer has a postal address (BG-8)", d => MissingAddress(d, d.Buyer, "buyer", "cac:AccountingCustomerParty")),
        new("BR-11", RuleGroup.MandatoryFields, "The buyer address has a country (BT-55)", d => MissingCountry(d.Buyer?.At("cac:PostalAddress"), "buyer")),

        new("BR-17", RuleGroup.MandatoryFields, "A payee (BG-10) is named and differs from the seller (BT-59)", PayeeProblems),

        new("BR-18", RuleGroup.MandatoryFields, "A tax representative (BG-11) has a name (BT-62)", d =>
            from e in d.Root.All("cac:TaxRepresentativeParty")
            where !e.Has("cac:PartyName/cbc:Name")
            select new Problem(e, "The seller's tax representative has no name.", "Add cac:PartyName/cbc:Name inside cac:TaxRepresentativeParty.")),
        new("BR-19", RuleGroup.MandatoryFields, "A tax representative has a postal address (BG-12)", d =>
            from e in d.Root.All("cac:TaxRepresentativeParty")
            where e.At("cac:PostalAddress") is null
            select new Problem(e, "The seller's tax representative has no postal address.", "Add cac:PostalAddress inside cac:TaxRepresentativeParty.")),
        new("BR-20", RuleGroup.MandatoryFields, "The tax representative address has a country (BT-69)", d =>
            d.Root.All("cac:TaxRepresentativeParty/cac:PostalAddress").SelectMany(a => MissingCountry(a, "tax representative"))),
        new("BR-56", RuleGroup.MandatoryFields, "A tax representative has a VAT number (BT-63)", d =>
            from e in d.Root.All("cac:TaxRepresentativeParty")
            where !HasVatNumber(e)
            select new Problem(e, "The seller's tax representative has no VAT number.",
                "Add cac:PartyTaxScheme with cbc:CompanyID (the VAT number) and cac:TaxScheme/cbc:ID set to VAT.")),

        new("BR-57", RuleGroup.MandatoryFields, "A delivery address (BG-15) has a country (BT-80)", d =>
            d.Root.All("cac:Delivery/cac:DeliveryLocation/cac:Address").SelectMany(a => MissingCountry(a, "delivery"))),

        new("BR-62", RuleGroup.MandatoryFields, "The seller's electronic address says which scheme it uses (BT-34)", d => MissingScheme(d.Seller, "seller")),
        new("BR-63", RuleGroup.MandatoryFields, "The buyer's electronic address says which scheme it uses (BT-49)", d => MissingScheme(d.Buyer, "buyer")),

        new("BR-CO-26", RuleGroup.MandatoryFields, "The seller can be identified by an identifier, a registration number or a VAT number (BT-29, BT-30, BT-31)", d =>
            When(d.Seller is not null && !HasVatNumber(d.Seller)
                && !d.Seller.All("cac:PartyIdentification/cbc:ID").Any(id => id.Attribute("schemeID")?.Value != "SEPA" && id.Value.Trim().Length > 0)
                && !d.Seller.Has("cac:PartyLegalEntity/cbc:CompanyID"), () => new(d.Seller!,
                "The seller has no identifier, so the buyer's system cannot match the supplier automatically. A SEPA creditor ID does not count.",
                "Add at least one: the VAT number (cac:PartyTaxScheme/cbc:CompanyID), the company registration number (cac:PartyLegalEntity/cbc:CompanyID) or another seller ID (cac:PartyIdentification/cbc:ID)."))),

        new("BR-CO-09", RuleGroup.CodeLists, "VAT numbers start with a country prefix (BT-31, BT-48, BT-63)", d =>
            from e in d.Root.Descendants(Ubl.Cac + "PartyTaxScheme").Where(VatSums.IsVat)
            let number = e.TextAt("cbc:CompanyID")
            // Greece uses EL instead of its ISO code GR.
            where number.Length < 2 || !(CodeLists.Countries.Contains(number[..2]) || number[..2] == "EL")
            select new Problem(e.At("cbc:CompanyID") ?? e,
                $"The VAT number {Text.Quote(number)} does not start with a known two-letter country prefix.",
                "Put the country code in front of the number, for example SI12345678 or DE123456789. If this is a national tax number and not a VAT number, use a tax scheme other than VAT.")),
    ];

    /// <summary>True when the party has a VAT number, as opposed to another kind of tax registration.</summary>
    public static bool HasVatNumber(XElement? party) =>
        party is not null && party.All("cac:PartyTaxScheme").Any(s => VatSums.IsVat(s) && s.Has("cbc:CompanyID"));

    private static IEnumerable<Problem> MissingName(UblDocument d, XElement? party, string who, string container) =>
        When(party is null || !party.Has(LegalName), () => new(party ?? d.Root,
            $"The {who}'s legal name is missing.",
            $"Add {LegalName} inside {container}/cac:Party. cac:PartyName is the trading name and does not count."));

    private static IEnumerable<Problem> MissingAddress(UblDocument d, XElement? party, string who, string container) =>
        When(party?.At("cac:PostalAddress") is null, () => new(party ?? d.Root,
            $"The {who}'s postal address is missing.",
            $"Add cac:PostalAddress inside {container}/cac:Party. At least the country is needed."));

    private static IEnumerable<Problem> MissingCountry(XElement? address, string who) =>
        When(address is not null && !address.Has(Country), () => new(address!, $"The {who} address has no country code.", CountryHint));

    private static IEnumerable<Problem> MissingScheme(XElement? party, string who) =>
        from e in party?.All("cbc:EndpointID") ?? []
        where string.IsNullOrWhiteSpace(e.Attribute("schemeID")?.Value)
        select new Problem(e, $"The {who}'s electronic address {Text.Quote(e.Value)} does not say what kind of address it is.",
            "Add a schemeID attribute to cbc:EndpointID, for example 0088 for a GLN or 9930 for a German VAT number.");

    private static IEnumerable<Problem> PayeeProblems(UblDocument d)
    {
        foreach (var payee in d.Root.All("cac:PayeeParty"))
        {
            var name = payee.TextAt("cac:PartyName/cbc:Name");
            if (name.Length == 0)
            {
                yield return new(payee, "A separate payee is given without a name.", "Add cac:PartyName/cbc:Name, or remove cac:PayeeParty if the seller is paid directly.");
                continue;
            }

            var id = payee.TextAt("cac:PartyIdentification/cbc:ID");
            var sameName = name == d.Seller?.TextAt("cac:PartyName/cbc:Name");
            var sameId = id.Length > 0 && d.Seller is not null && d.Seller.All("cac:PartyIdentification/cbc:ID").Any(e => e.Value.Trim() == id);
            if (sameName || sameId)
            {
                yield return new(payee, $"The payee {Text.Quote(name)} is the same party as the seller.",
                    "Remove cac:PayeeParty. It is only for payment to somebody other than the seller, such as a factoring company.");
            }
        }
    }
}
