using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public record ShipmentRecord
{
    public long? ShipmentId { get; set; }
    public long OrderId { get; set; }
    public string? Carrier { get; set; }
    public string? ServiceLevel { get; set; }
    public string? TrackingNumber { get; set; }
    public ShipmentStatus Status { get; set; } = ShipmentStatus.Pending;
    public DateTime? ShippedUtc { get; set; }
    public DateTime? DeliveredUtc { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime ModifiedUtc { get; set; }
    public string? JsonData { get; set; }

    [NotMapped] public IReadOnlyList<ShipmentItemRecord> Items { get; set; } = [];
    [NotMapped] public IReadOnlyList<TrackingEventRecord> TrackingEvents { get; set; } = [];

    public static IValidator<ShipmentRecord> Validator { get; } = new Validator<ShipmentRecord>()
        .RuleFor(x => x.OrderId).Must(x => x > 0, _ => "is required")
        .RuleFor(x => x.Status).ValidEnum()
        .Build();
}

public record ShipmentItemRecord
{
    public long ShipmentItemId { get; set; }
    public long ShipmentId { get; set; }
    public long OrderItemId { get; set; }
    public string Sku { get; set; } = null!;
    public string ProductName { get; set; } = null!;
    public string Size { get; set; } = null!;
    public string Color { get; set; } = null!;
    public int Quantity { get; set; }
    public DateTime CreatedUtc { get; set; }
    public string? JsonData { get; set; }
}

public record TrackingEventRecord
{
    public long? TrackingEventId { get; set; }
    public long ShipmentId { get; set; }
    public string StatusCode { get; set; } = null!;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public DateTime? EventUtc { get; set; }
    public DateTime CreatedUtc { get; set; }
    public string? JsonData { get; set; }

    public static IValidator<TrackingEventRecord> Validator { get; } = new Validator<TrackingEventRecord>()
        .RuleFor(x => x.ShipmentId).Must(x => x > 0, _ => "is required")
        .RuleFor(x => x.StatusCode).NotEmpty()
        .Build();
}

[JsonConverter(typeof(JsonStringEnumConverter<ShipmentStatus>))]
public enum ShipmentStatus
{
    Pending,
    Shipped,
    InTransit,
    Delivered,
    Returned,
    Exception,
}

public static class ShipmentRecordExtensions
{
    public static Option Validate(this ShipmentRecord record) => ShipmentRecord.Validator.Validate(record).ToOptionStatus();
    public static Option Validate(this TrackingEventRecord record) => TrackingEventRecord.Validator.Validate(record).ToOptionStatus();
}
