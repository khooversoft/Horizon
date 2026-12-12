using System.ComponentModel.DataAnnotations.Schema;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public record OrderRecord
{
    public long? OrderId { get; set; }
    public long? CustomerId { get; set; }
    public string Email { get; set; } = null!;
    public string Status { get; set; } = OrderStatus.Pending;
    public string CurrencyCode { get; set; } = "USD";
    public int SubtotalCents { get; set; }
    public int ShippingCents { get; set; }
    public int TaxCents { get; set; }
    public int DiscountCents { get; set; }
    public int TotalCents { get; set; }
    public string? ShipName { get; set; }
    public string? ShipLine1 { get; set; }
    public string? ShipLine2 { get; set; }
    public string? ShipCity { get; set; }
    public string? ShipRegion { get; set; }
    public string? ShipPostalCode { get; set; }
    public string? ShipCountryCode { get; set; }
    public DateTime? PlacedUtc { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime ModifiedUtc { get; set; }
    public string? JsonData { get; set; }

    [NotMapped] public IReadOnlyList<OrderItemRecord> Items { get; set; } = [];

    public static IValidator<OrderRecord> Validator { get; } = new Validator<OrderRecord>()
        .RuleFor(x => x.Email).ValidEmail()
        .RuleFor(x => x.CurrencyCode).NotEmpty()
        .RuleFor(x => x.ShippingCents).Must(x => x >= 0, _ => "must be >= 0")
        .RuleFor(x => x.TaxCents).Must(x => x >= 0, _ => "must be >= 0")
        .RuleFor(x => x.DiscountCents).Must(x => x >= 0, _ => "must be >= 0")
        .Build();
}

public record OrderItemRecord
{
    public long OrderItemId { get; set; }
    public long OrderId { get; set; }
    public long VariantId { get; set; }
    public string Sku { get; set; } = null!;
    public string ProductName { get; set; } = null!;
    public string Size { get; set; } = null!;
    public string Color { get; set; } = null!;
    public int UnitPriceCents { get; set; }
    public int Quantity { get; set; }
    public int LineTotalCents { get; set; }
    public int ShippedQty { get; set; }
    public DateTime CreatedUtc { get; set; }
    public string? JsonData { get; set; }
}

public static class OrderStatus
{
    public const string Pending = "pending";
    public const string Paid = "paid";
    public const string PartiallyShipped = "partially_shipped";
    public const string Shipped = "shipped";
    public const string Delivered = "delivered";
    public const string Cancelled = "cancelled";
    public const string Refunded = "refunded";
    public static IReadOnlyList<string> All { get; } = [Pending, Paid, PartiallyShipped, Shipped, Delivered, Cancelled, Refunded];
}

public static class OrderRecordExtensions
{
    public static Option Validate(this OrderRecord record) => OrderRecord.Validator.Validate(record).ToOptionStatus();
}
