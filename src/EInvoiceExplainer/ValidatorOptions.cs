namespace EInvoiceExplainer;

/// <summary>Safety limits for reading XML.</summary>
public sealed record ValidatorOptions
{
    /// <summary>Largest accepted file in bytes. Default: 20 MB, which leaves room for embedded attachments.</summary>
    public long MaxBytes { get; init; } = 20 * 1024 * 1024;

    /// <summary>Deepest accepted element nesting. Real invoices stay far below the default of 64.</summary>
    public int MaxDepth { get; init; } = 64;
}
