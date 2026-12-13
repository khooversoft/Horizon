using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

/// <summary>
/// Link between a variant and a shared <see cref="ImageRecord"/>. Key and image fields are read-only (populated by get/list).
/// </summary>
public record VariantImageRecord
{
    public long? VariantImageId { get; set; }
    public long VariantId { get; set; }
    public string? VariantKey { get; set; }
    public long ProductId { get; set; }
    public string? ProductKey { get; set; }
    public long ImageId { get; set; }
    public string? ImageKey { get; set; }
    public string? DatalakePath { get; set; }
    public string? ContentType { get; set; }
    public string? AltText { get; set; }

    public static IValidator<VariantImageRecord> Validator { get; } = new Validator<VariantImageRecord>()
        .RuleFor(x => x.VariantId).Must(x => x > 0, _ => "is required")
        .RuleFor(x => x.ImageId).Must(x => x > 0, _ => "is required")
        .Build();
}

public static class VariantImageRecordExtensions
{
    public static Option Validate(this VariantImageRecord record) => VariantImageRecord.Validator.Validate(record).ToOptionStatus();
}
