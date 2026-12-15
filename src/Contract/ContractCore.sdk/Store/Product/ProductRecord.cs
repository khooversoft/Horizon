using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Toolbox.Data;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public record ProductRecord : IPrimaryKey
{
    public long? IdentityId => ProductId;
    public string PrimaryKey => ProductKey;

    public long? ProductId { get; set; }

    [ModelIdentity]
    [ModelEditor(Editor = ModelEditor.Text, IsRequired = true, Description = "The email address of the customer")]
    public string ProductKey { get; set; } = null!;

    [ModelEditor(Editor = ModelEditor.Text, IsRequired = true, Description = "The first name of the product")]
    [ModelGrid(Order = 0, Style = "width: 30px")]
    public string Name { get; set; } = null!;

    [ModelEditor(Editor = ModelEditor.Text, IsRequired = true, Description = "The description of the product")]
    [ModelGrid(Order = 1)]
    public string? Description { get; set; }

    [ModelTitle("Price")]
    [ModelEditor(Editor = ModelEditor.MoneyMD2, IsRequired = true, Description = "The base price of the product in cents")]
    [ModelGrid(Order = 2, Style = "width: 20px")]
    public int BasePriceCents { get; set; }

    [ModelEditor(Editor = ModelEditor.Text, IsRequired = true, Description = "The currency code")]
    public string CurrencyCode { get; set; } = "USD";

    [ModelEditor(Editor = ModelEditor.DropDown, IsRequired = true, Description = "The currency code", DropDownSource = nameof(ProductStatus))]
    [ModelGrid(Order = 3, Style = "width: 20px")]
    public ProductStatus Status { get; set; } = ProductStatus.Draft;

    [ModelEditor(Editor = ModelEditor.DisplayOnly, Description = "The date and time when the customer was created")]
    public DateTime CreatedUtc { get; set; }

    [ModelEditor(Editor = ModelEditor.DisplayOnly, Description = "The date and time when the customer was last modified")]
    public DateTime ModifiedUtc { get; set; }

    [ModelEditor(Editor = ModelEditor.DisplayOnly, Description = "The JSON representation of the customer data")]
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
