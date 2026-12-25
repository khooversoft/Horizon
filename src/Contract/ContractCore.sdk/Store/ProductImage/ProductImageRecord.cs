using Toolbox.Data;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

/// <summary>
/// Link between a product and a shared <see cref="ImageRecord"/>. Image fields are read-only (populated by get/list).
/// </summary>
public record ProductImageRecord
{
    public long? ProductImageId { get; set; }
    public long ProductId { get; set; }
    public string ProductKey { get; set; } = null!;
    public long ImageId { get; set; }

    [ModelTitle(Title = "Image Key", Description = "The unique key for the image")]
    [ModelEditor(IsRequired = true, Order = 0, MaxLength = 50)]
    public string? ImageKey { get; set; }

    [ModelTitle(Title = "Image Blob Path", Description = "The path to the image blob")]
    [ModelEditor(IsRequired = true, Order = 0, MaxLength = 50)]
    public string? ImageBlobPath { get; set; }

    [ModelTitle(Title = "Content Type", Description = "The MIME type of the image")]
    [ModelEditor(IsRequired = true, Order = 0, MaxLength = 50)]
    public string? ContentType { get; set; }

    [ModelTitle(Title = "Alt Text", Description = "The alternative text for the image")]
    [ModelEditor(IsRequired = true, Order = 0, MaxLength = 50)]
    public string? AltText { get; set; }

    public static IValidator<ProductImageRecord> Validator { get; } = new Validator<ProductImageRecord>()
        .RuleFor(x => x.ProductId).Must(x => x > 0, _ => "is required")
        .RuleFor(x => x.ImageId).Must(x => x > 0, _ => "is required")
        .Build();
}

public static class ProductImageRecordExtensions
{
    public static Option Validate(this ProductImageRecord record) => ProductImageRecord.Validator.Validate(record).ToOptionStatus();
}
