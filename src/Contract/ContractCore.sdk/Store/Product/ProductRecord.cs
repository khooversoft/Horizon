using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public record ProductRecord
{
    public long? ProductId { get; set; }
    public string ProductKey { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int BasePriceCents { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public ProductStatus Status { get; set; } = ProductStatus.Draft;
    public DateTime CreatedUtc { get; set; }
    public DateTime ModifiedUtc { get; set; }
    public string? JsonData { get; set; }

    public static IValidator<ProductRecord> Validator { get; } = new Validator<ProductRecord>()
        .RuleFor(x => x.ProductKey).NotEmpty()
        .RuleFor(x => x.Name).NotEmpty()
        .RuleFor(x => x.BasePriceCents).Must(x => x >= 0, _ => "must be >= 0")
        .RuleFor(x => x.CurrencyCode).NotEmpty()
        .RuleFor(x => x.Status).ValidEnum()
        .Build();
}

[JsonConverter(typeof(JsonStringEnumConverter<ProductStatus>))]
public enum ProductStatus
{
    Draft,
    Active,
    Archived,
}

public static class ProductRecordExtensions
{
    public static Option Validate(this ProductRecord record) => ProductRecord.Validator.Validate(record).ToOptionStatus();
}
