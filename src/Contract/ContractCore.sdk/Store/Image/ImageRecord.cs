using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

/// <summary>
/// Image stored in Azure Data Lake, shared by products and variants. <see cref="DatalakePath"/> is relative to the configured container/base path.
/// </summary>
public record ImageRecord
{
    public long? ImageId { get; set; }
    public string ImageKey { get; set; } = null!;
    public string DatalakePath { get; set; } = null!;
    public string? ContentType { get; set; }
    public string? AltText { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime ModifiedUtc { get; set; }
    public string? JsonData { get; set; }

    public static IValidator<ImageRecord> Validator { get; } = new Validator<ImageRecord>()
        .RuleFor(x => x.ImageKey).NotEmpty()
        .RuleFor(x => x.ImageKey).Must(x => x is null || x.Length <= ImageRecordTool.MaxImageKeyLength, _ => $"must be <= {ImageRecordTool.MaxImageKeyLength} characters")
        .RuleFor(x => x.DatalakePath).NotEmpty()
        .RuleFor(x => x.DatalakePath).Must(x => x is null || x.Length <= ImageRecordTool.MaxDatalakePathLength, _ => $"must be <= {ImageRecordTool.MaxDatalakePathLength} characters")
        .RuleFor(x => x.ContentType).Must(x => x is null || x.Length <= ImageRecordTool.MaxContentTypeLength, _ => $"must be <= {ImageRecordTool.MaxContentTypeLength} characters")
        .RuleFor(x => x.AltText).Must(x => x is null || x.Length <= ImageRecordTool.MaxAltTextLength, _ => $"must be <= {ImageRecordTool.MaxAltTextLength} characters")
        .Build();
}

public static class ImageRecordTool
{
    public const int MaxImageKeyLength = 100;
    public const int MaxDatalakePathLength = 800;
    public const int MaxContentTypeLength = 100;
    public const int MaxAltTextLength = 400;

    public static Option Validate(this ImageRecord record) => ImageRecord.Validator.Validate(record).ToOptionStatus();
}
