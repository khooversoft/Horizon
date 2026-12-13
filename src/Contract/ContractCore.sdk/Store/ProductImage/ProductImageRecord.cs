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
    public string? ProductKey { get; set; }
    public long ImageId { get; set; }
    public string? ImageKey { get; set; }
    public string? DatalakePath { get; set; }
    public string? ContentType { get; set; }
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
