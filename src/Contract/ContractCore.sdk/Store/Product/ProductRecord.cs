using System.Text.Json.Serialization;
using Toolbox.Data;
using Toolbox.Extensions;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public record ProductRecord : IPrimaryKey
{
    public long? IdentityId => ProductId;
    public string PrimaryKey => ProductKey;

    public long? ProductId { get; set; }

    [ModelTitle(Title = "Product Key", Description = "The unique key for the product")]
    [ModelEditor(IsRequired = true, Order = 0, MaxLength = 50)]
    public string ProductKey { get; set; } = null!;

    [ModelTitle(Title = "Name", Description = "The name of the product")]
    [ModelEditor(IsRequired = true, Order = 1, MaxLength = 50)]
    public string Name { get; set; } = null!;

    [ModelTitle(Title = "Description", Description = "The description of the product")]
    [ModelEditor(IsRequired = false, Order = 2, MaxLength = 100)]
    public string? Description { get; set; }

    [ModelTitle(Title = "Base Price", Description = "The base price of the product in cents")]
    [ModelEditor(IsRequired = true, Order = 3)]
    public int BasePriceCents { get; set; }

    [ModelTitle(Title = "Currency Code", Description = "The currency code for the product price")]
    [ModelEditor(IsRequired = true, Order = 4, Options = new[] { "USD", "EUR", "GBP", "JPY", "CAD", "AUD" })]
    public string CurrencyCode { get; set; } = "USD";

    [ModelTitle(Title = "Status", Description = "The status of the product")]
    [ModelEditor(IsRequired = true, Order = 5)]
    public ProductStatus Status { get; set; } = ProductStatus.Draft;

    [ModelTitle(Title = "Created UTC", Description = "The UTC date and time when the product was created")]
    [ModelEditor(IsReadOnly = true, Order = 6)]
    public DateTime CreatedUtc { get; set; }

    [ModelTitle(Title = "Modified UTC", Description = "The UTC date and time when the product was last modified")]
    [ModelEditor(IsReadOnly = true, Order = 7)]
    public DateTime ModifiedUtc { get; set; }

    [ModelTitle(Title = "Images", Description = "The images of the product")]
    [ModelEditor(Order = 8)]
    public IReadOnlyList<ProductImageRecord> Images { get; set; } = [];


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

public static class ProductRecordTool
{
    public static Option Validate(this ProductRecord record) => ProductRecord.Validator.Validate(record).ToOptionStatus();

    /// <summary>
    /// Model schema for ProductRecord record
    /// </summary>
    public static ModelSchema Schema { get; } = new ModelSchema
    {
        Properties = [
            new PropertySchema(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.ProductKey), "Product Key", "The unique key for the product", isRequired: true, isPrimaryKey: true),
            new PropertySchema(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.Name), "Name", "The name of the product", isRequired: true),
            new PropertySchema(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.Description), "Description", "The description of the product"),
            new PropertySchema(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.BasePriceCents), "Price", "The base price of the product in cents", ModelEditor.MoneyMD2),
            new PropertySchema(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.CurrencyCode), "Currency Code", "The currency code", isRequired: true),
            new PropertySchema(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.Status), "Status", "The status of the product", ModelEditor.DropDown),
            new PropertySchema(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.CreatedUtc), "Created Utc", "The date and time when the product was created", ModelEditor.DisplayOnly),
            new PropertySchema(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.ModifiedUtc), "Modified Utc", "The date and time when the product was last modified", ModelEditor.DisplayOnly),
            new PropertySchema(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.JsonData), "Json Data", "The JSON representation of the product data", ModelEditor.DisplayOnly),
            ],

        SupportFavorite = true,

        GridColumns = [
            new SchemaColumn(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.Name), 1, "width: 30px"),
            new SchemaColumn(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.Description), 2),
            new SchemaColumn(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.BasePriceCents), 3, "width: 20px"),
            new SchemaColumn(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.Status), 4, "width: 20px"),
            ],

        RowOptions = [
            new KeyValue<string>("edit", "Edit"),
            new KeyValue<string>("delete", "Delete"),
            new KeyValue<string>("favorite", "Favorite"),
            ],

        InputSections = [
            new InputSection
            {
                Title = "Identity",
                Elements = [
                    new InputElement(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.ProductKey)),
                ]
            },
            new InputSection
            {
                Title = "Product Details",
                Elements = [
                    new InputElement(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.Name)),
                    new InputElement(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.Description)),
                    new InputElement(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.BasePriceCents)),
                    new InputElement(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.CurrencyCode)),
                    new InputElement(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.Status)),
                ]
            },
            new InputSection
            {
                Title = "Details",
                Elements = [
                    new InputElement(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.CreatedUtc)),
                    new InputElement(TypeTool<ProductRecord>.IdentityOf((ProductRecord x) => x.ModifiedUtc)),
                ]
            }
        ],
    };
}
