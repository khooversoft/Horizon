using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

/// <summary>
/// Reference to a product image stored in Azure Data Lake. <see cref="DatalakePath"/> is relative to the configured container/base path.
/// </summary>
public record ProductImageRecord
{
    public long? ProductImageId { get; set; }
    public long ProductId { get; set; }
    public string DatalakePath { get; set; } = null!;
    public string? ContentType { get; set; }
    public string? AltText { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime ModifiedUtc { get; set; }
    public string? JsonData { get; set; }

    public static IValidator<ProductImageRecord> Validator { get; } = new Validator<ProductImageRecord>()
        .RuleFor(x => x.ProductId).Must(x => x > 0, _ => "is required")
        .RuleFor(x => x.DatalakePath).NotEmpty()
        .RuleFor(x => x.DatalakePath).Must(x => x.Length <= ImageRecordTool.MaxDatalakePathLength, _ => $"must be <= {ImageRecordTool.MaxDatalakePathLength} characters")
        .RuleFor(x => x.ContentType).Must(x => x is null || x.Length <= ImageRecordTool.MaxContentTypeLength, _ => $"must be <= {ImageRecordTool.MaxContentTypeLength} characters")
        .RuleFor(x => x.AltText).Must(x => x is null || x.Length <= ImageRecordTool.MaxAltTextLength, _ => $"must be <= {ImageRecordTool.MaxAltTextLength} characters")
        .RuleFor(x => x.SortOrder).Must(x => x >= 0, _ => "must be >= 0")
        .Build();
}

public static class ProductImageRecordExtensions
{
    public static Option Validate(this ProductImageRecord record) => ProductImageRecord.Validator.Validate(record).ToOptionStatus();
}

/// <summary>
/// Column limits shared by product and variant image tables.
/// </summary>
public static class ImageRecordTool
{
    public const int MaxDatalakePathLength = 800;
    public const int MaxContentTypeLength = 100;
    public const int MaxAltTextLength = 400;
}
