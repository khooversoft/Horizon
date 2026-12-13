using System.ComponentModel.DataAnnotations.Schema;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;


public enum VariantStatus
{
    Active,
    Inactive
}

public record VariantRecord
{
    public long? VariantId { get; set; }
    public long ProductId { get; set; }
    public string? ProductKey { get; set; }
    public string VariantKey { get; set; } = null!;
    public string? ProductName { get; set; }
    public string Sku { get; set; } = null!;
    public string Size { get; set; } = null!;
    public string Color { get; set; } = null!;
    public int? PriceCents { get; set; }
    public int EffectivePriceCents { get; set; }
    public string? CurrencyCode { get; set; }
    public int StockQty { get; set; }
    public VariantStatus Status { get; set; } = VariantStatus.Active;
    public DateTime CreatedUtc { get; set; }
    public DateTime ModifiedUtc { get; set; }
    public string? JsonData { get; set; }

    public static IValidator<VariantRecord> Validator { get; } = new Validator<VariantRecord>()
        .RuleFor(x => x.ProductId).Must(x => x > 0, _ => "is required")
        .RuleFor(x => x.VariantKey).NotEmpty()
        .RuleFor(x => x.Sku).NotEmpty()
        .RuleFor(x => x.Size).NotEmpty()
        .RuleFor(x => x.Color).NotEmpty()
        .RuleFor(x => x.PriceCents).Must(x => x is null || x >= 0, _ => "must be >= 0")
        .RuleFor(x => x.StockQty).Must(x => x >= 0, _ => "must be >= 0")
        .RuleFor(x => x.Status).ValidEnum()
        .Build();
}


public static class VariantRecordExtensions
{
    public static Option Validate(this VariantRecord record) => VariantRecord.Validator.Validate(record).ToOptionStatus();
}
