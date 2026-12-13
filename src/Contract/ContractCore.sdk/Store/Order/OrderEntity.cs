using System.Data;
using ContractCore.sdk.Application;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Toolbox.Data;
using Toolbox.Security;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public class OrderEntity
{
    private readonly ISqlClient _client;
    private readonly ILogger<OrderEntity> _logger;
    private readonly IAuthAccess? _authAccess;
    private readonly IStoreNotify? _storeNotify;

    public OrderEntity(ISqlClient client, ILogger<OrderEntity> logger, IAuthAccess? authAccess = null, IStoreNotify? storeNotify = null)
    {
        _client = client.NotNull();
        _logger = logger.NotNull();

        _authAccess = authAccess;
        _storeNotify = storeNotify;
    }

    /// <summary>
    /// Create (OrderId is null) or update a pending order, returns the OrderId
    /// </summary>
    public async Task<Option<long>> Save(OrderRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await _client.Query()
            .SetCommand("[App].[order-save]", CommandType.StoredProcedure)
            .AddParameter("@OrderId", record.OrderId)
            .AddParameter("@CustomerId", record.CustomerId)
            .AddParameter("@Email", record.Email)
            .AddParameter("@CurrencyCode", record.CurrencyCode)
            .AddParameter("@ShippingCents", record.ShippingCents)
            .AddParameter("@TaxCents", record.TaxCents)
            .AddParameter("@DiscountCents", record.DiscountCents)
            .AddParameter("@ShipName", record.ShipName)
            .AddParameter("@ShipLine1", record.ShipLine1)
            .AddParameter("@ShipLine2", record.ShipLine2)
            .AddParameter("@ShipCity", record.ShipCity)
            .AddParameter("@ShipRegion", record.ShipRegion)
            .AddParameter("@ShipPostalCode", record.ShipPostalCode)
            .AddParameter("@ShipCountryCode", record.ShipCountryCode)
            .AddParameter("@JsonData", record.JsonData)
            .ExecuteSingle<IdReturnRecord, long>(x => x.Id);

        _storeNotify?.Notify(result, $"Saved order for {record.Email}", $"Failed to save order for {record.Email}");
        return result;
    }

    public async Task<Option<OrderRecord>> AddItem(long orderId, long variantId, int quantity, string? jsonData = null)
    {
        quantity.Assert(x => x > 0, "quantity must be > 0");

        var result = await _client.Query()
            .SetCommand("[App].[order-item-add]", CommandType.StoredProcedure)
            .AddParameter("@OrderId", orderId)
            .AddParameter("@VariantId", variantId)
            .AddParameter("@Quantity", quantity)
            .AddParameter("@JsonData", jsonData)
            .Execute(ReadOrder)
            .ToSingleAsync();

        _storeNotify?.Notify(result, $"Added item to order {orderId}", $"Failed to add item to order {orderId}");
        return result;
    }

    public async Task<Option<OrderRecord>> SetStatus(long orderId, OrderStatus status)
    {
        status.Assert(x => Enum.IsDefined(x), x => $"invalid status '{x}'");

        var result = await _client.Query()
            .SetCommand("[App].[order-status-set]", CommandType.StoredProcedure)
            .AddParameter("@OrderId", orderId)
            .AddParameter("@Status", status)
            .Execute(ReadOrder)
            .ToSingleAsync();

        _storeNotify?.Notify(result, $"Set order {orderId} status to {status}", $"Failed to set order {orderId} status to {status}");
        return result;
    }

    public async Task<Option<OrderRecord>> Get(long orderId)
    {
        return await _client.Query()
            .SetCommand("[App].[order-get]", CommandType.StoredProcedure)
            .AddParameter("@OrderId", orderId)
            .Execute(ReadOrder)
            .ToSingleAsync();
    }

    public async Task<Option<IReadOnlyList<OrderRecord>>> List(long? customerId = null, string? email = null, OrderStatus? status = null, int offset = 0, int pageSize = 100)
    {
        return await _client.Query()
            .SetCommand("[App].[order-list]", CommandType.StoredProcedure)
            .AddParameter("@CustomerId", customerId)
            .AddParameter("@Email", email)
            .AddParameter("@Status", status)
            .AddParameter("@Offset", offset)
            .AddParameter("@PageSize", pageSize)
            .Execute<OrderRecord>();
    }

    /// <summary>
    /// Delete a pending or cancelled order with its items, payments and shipments; a pending order's stock is restored
    /// </summary>
    public async Task<Option> Delete(long orderId)
    {
        var result = await _client.Query()
            .SetCommand("[App].[order-delete]", CommandType.StoredProcedure)
            .AddParameter("@OrderId", orderId)
            .ExecuteNonQuery();

        _storeNotify?.Notify(result, $"Deleted order {orderId}", $"Failed to delete order {orderId}");
        return result.ToOptionStatus();
    }

    // [App].[order-get] returns the order header followed by its items
    private static IReadOnlyList<OrderRecord> ReadOrder(SqlDataReader reader)
    {
        var orders = reader.MapToList<OrderRecord>();
        if (orders.Count != 1 || !reader.NextResult()) return orders;

        var items = reader.MapToList<OrderItemRecord>();
        return [orders[0] with { Items = items }];
    }
}
