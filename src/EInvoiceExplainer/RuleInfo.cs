namespace EInvoiceExplainer;

/// <summary>The kind of check a rule performs.</summary>
public enum RuleGroup
{
    /// <summary>The tool's own checks that the file can be read reliably.</summary>
    Reading,

    /// <summary>Information that must be present.</summary>
    MandatoryFields,

    /// <summary>Totals, sums and rounding.</summary>
    Totals,

    /// <summary>At most two decimals on amounts.</summary>
    Decimals,

    /// <summary>The VAT breakdown and the conditions of each VAT category.</summary>
    Vat,

    /// <summary>Values that must come from a published code list.</summary>
    CodeLists,
}

/// <summary>Describes a rule this library checks.</summary>
/// <param name="Id">Rule ID.</param>
/// <param name="Group">Kind of check.</param>
/// <param name="Severity">Severity of the findings it produces.</param>
/// <param name="Title">Short description in this project's own words.</param>
public sealed record RuleInfo(string Id, RuleGroup Group, Severity Severity, string Title);
