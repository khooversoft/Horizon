using System.Data;
using ContractCore.sdk.Application;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Toolbox.Data;
using Toolbox.Security;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public class ShipmentEntity
{
    private readonly ISqlClient _client;
    private readonly ILogger<ShipmentEntity> _logger;
    private readonly IAuthAccess? _authAccess;
    private readonly IStoreNotify? _storeNotify;

    public ShipmentEntity(ISqlClient client, ILogger<ShipmentEntity> logger, IAuthAccess? authAccess = null, IStoreNotify? storeNotify = null)
    {
        _client = client.NotNull();
        _logger = logger.NotNull();

        _authAccess = authAccess;
        _storeNotify = storeNotify;
    }

    /// <summary>
    /// Create (ShipmentId is null) or update a shipment for an order, returns the ShipmentId
    /// </summary>
    public async Task<Option<long>> Save(ShipmentRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await _client.Query()
            .SetCommand("[App].[shipment-save]", CommandType.StoredProcedure)
            .AddParameter("@ShipmentId", record.ShipmentId)
            .AddParameter("@OrderId", record.OrderId)
            .AddParameter("@Carrier", record.Carrier)
            .AddParameter("@ServiceLevel", record.ServiceLevel)
            .AddParameter("@TrackingNumber", record.TrackingNumber)
            .AddParameter("@Status", record.Status)
            .AddParameter("@JsonData", record.JsonData)
            .ExecuteSingle<IdReturnRecord, long>(x => x.Id);

        _storeNotify?.Notify(result, $"Saved shipment for order {record.OrderId}", $"Failed to save shipment for order {record.OrderId}");
        return result;
    }

    public async Task<Option<ShipmentRecord>> AddItem(long shipmentId, long orderItemId, int quantity, string? jsonData = null)
    {
        quantity.Assert(x => x > 0, "quantity must be > 0");

        var result = await _client.Query()
            .SetCommand("[App].[shipment-item-add]", CommandType.StoredProcedure)
            .AddParameter("@ShipmentId", shipmentId)
            .AddParameter("@OrderItemId", orderItemId)
            .AddParameter("@Quantity", quantity)
            .AddParameter("@JsonData", jsonData)
            .Execute(ReadShipment)
            .ToSingleAsync();

        _storeNotify?.Notify(result, $"Added item to shipment {shipmentId}", $"Failed to add item to shipment {shipmentId}");
        return result;
    }

    public async Task<Option<TrackingEventRecord>> AddTrackingEvent(TrackingEventRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await _client.Query()
            .SetCommand("[App].[tracking-event-add]", CommandType.StoredProcedure)
            .AddParameter("@ShipmentId", record.ShipmentId)
            .AddParameter("@StatusCode", record.StatusCode)
            .AddParameter("@Description", record.Description)
            .AddParameter("@Location", record.Location)
            .AddParameter("@EventUtc", record.EventUtc)
            .AddParameter("@JsonData", record.JsonData)
            .Execute<TrackingEventRecord>()
            .ToSingleAsync();

        _storeNotify?.Notify(result, $"Added tracking event to shipment {record.ShipmentId}", $"Failed to add tracking event to shipment {record.ShipmentId}");
        return result;
    }

    public async Task<Option<ShipmentRecord>> Get(long shipmentId)
    {
        return await _client.Query()
            .SetCommand("[App].[shipment-get]", CommandType.StoredProcedure)
            .AddParameter("@ShipmentId", shipmentId)
            .Execute(ReadShipment)
            .ToSingleAsync();
    }

    public async Task<Option<IReadOnlyList<ShipmentRecord>>> List(long orderId)
    {
        return await _client.Query()
            .SetCommand("[App].[shipment-list]", CommandType.StoredProcedure)
            .AddParameter("@OrderId", orderId)
            .Execute<ShipmentRecord>();
    }

    /// <summary>
    /// Delete a shipment with its items and tracking events
    /// </summary>
    public async Task<Option> Delete(long shipmentId)
    {
        var result = await _client.Query()
            .SetCommand("[App].[shipment-delete]", CommandType.StoredProcedure)
            .AddParameter("@ShipmentId", shipmentId)
            .ExecuteNonQuery();

        _storeNotify?.Notify(result, $"Deleted shipment {shipmentId}", $"Failed to delete shipment {shipmentId}");
        return result.ToOptionStatus();
    }

    // [App].[shipment-get] returns the shipment header, its items, then its tracking events
    private static IReadOnlyList<ShipmentRecord> ReadShipment(SqlDataReader reader)
    {
        var shipments = reader.MapToList<ShipmentRecord>();
        if (shipments.Count != 1) return shipments;

        IReadOnlyList<ShipmentItemRecord> items = reader.NextResult() ? reader.MapToList<ShipmentItemRecord>() : [];
        IReadOnlyList<TrackingEventRecord> events = reader.NextResult() ? reader.MapToList<TrackingEventRecord>() : [];

        return [shipments[0] with { Items = items, TrackingEvents = events }];
    }
}
