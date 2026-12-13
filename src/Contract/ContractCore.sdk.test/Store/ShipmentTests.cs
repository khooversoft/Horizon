using ContractCore.sdk.test.Application;
using Microsoft.Data.SqlClient;
using Toolbox.Tools;

namespace ContractCore.sdk.test.Store;

public class ShipmentTests
{
    private readonly ITestOutputHelper _outputHelper;
    public ShipmentTests(ITestOutputHelper outputHelper) => _outputHelper = outputHelper;

    [Fact]
    public async Task CreatePending()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var record = new ShipmentRecord
        {
            OrderId = order.OrderId!.Value,
            Carrier = "UPS",
            ServiceLevel = "Ground",
            TrackingNumber = TestHost.Unique("1Z"),
            JsonData = "{\"boxes\":1}",
        };

        long shipmentId = (await host.Store.Shipments.Save(record)).BeOk().Value;
        (shipmentId > 0).BeTrue();

        var read = (await host.Store.Shipments.Get(shipmentId)).BeOk().Value;
        Normalize(read).Be(Normalize(record with { ShipmentId = shipmentId }));
        read.Status.Be(ShipmentStatus.Pending);
        read.ShippedUtc.BeNull();
        read.DeliveredUtc.BeNull();
        read.Items.Count.Be(0);
        read.TrackingEvents.Count.Be(0);
    }

    [Fact]
    public async Task CreateMinimal()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var record = new ShipmentRecord { OrderId = order.OrderId!.Value };

        long shipmentId = (await host.Store.Shipments.Save(record)).BeOk().Value;

        Normalize((await host.Store.Shipments.Get(shipmentId)).BeOk().Value).Be(Normalize(record with { ShipmentId = shipmentId }));
    }

    [Fact]
    public async Task CreateShippedSetsShippedUtc()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();

        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value, Status = ShipmentStatus.Shipped });

        shipment.Status.Be(ShipmentStatus.Shipped);
        shipment.ShippedUtc.NotNull();
        shipment.DeliveredUtc.BeNull();
    }

    [Fact]
    public async Task CreateDeliveredSetsShippedAndDeliveredUtc()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();

        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value, Status = ShipmentStatus.Delivered });

        shipment.Status.Be(ShipmentStatus.Delivered);
        shipment.ShippedUtc.NotNull();
        shipment.DeliveredUtc.NotNull();
    }

    [Fact]
    public async Task UpdateThroughLifecycle()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value });

        var labelled = shipment with { Carrier = "FedEx", ServiceLevel = "2Day", TrackingNumber = TestHost.Unique("fx"), JsonData = "{\"label\":true}" };
        (await host.Store.Shipments.Save(labelled)).BeOk().Value.Be(shipment.ShipmentId!.Value);
        var read = (await host.Store.Shipments.Get(shipment.ShipmentId!.Value)).BeOk().Value;
        Normalize(read).Be(Normalize(labelled));
        read.ShippedUtc.BeNull();

        (await host.Store.Shipments.Save(read with { Status = ShipmentStatus.InTransit })).BeOk();
        var inTransit = (await host.Store.Shipments.Get(shipment.ShipmentId!.Value)).BeOk().Value;
        inTransit.Status.Be(ShipmentStatus.InTransit);
        inTransit.ShippedUtc.NotNull();
        inTransit.DeliveredUtc.BeNull();

        (await host.Store.Shipments.Save(inTransit with { Status = ShipmentStatus.Delivered })).BeOk();
        var delivered = (await host.Store.Shipments.Get(shipment.ShipmentId!.Value)).BeOk().Value;
        delivered.Status.Be(ShipmentStatus.Delivered);
        delivered.ShippedUtc.Be(inTransit.ShippedUtc, "ShippedUtc is only set once");
        delivered.DeliveredUtc.NotNull();
        Normalize(delivered).Be(Normalize(labelled with { Status = ShipmentStatus.Delivered, ShippedUtc = delivered.ShippedUtc, DeliveredUtc = delivered.DeliveredUtc }));

        (await host.Store.Shipments.Save(delivered with { Status = ShipmentStatus.Returned })).BeOk();
        var returned = (await host.Store.Shipments.Get(shipment.ShipmentId!.Value)).BeOk().Value;
        returned.Status.Be(ShipmentStatus.Returned);
        returned.ShippedUtc.Be(delivered.ShippedUtc);
        returned.DeliveredUtc.Be(delivered.DeliveredUtc, "DeliveredUtc is only set once");
    }

    [Fact]
    public async Task UpdateUnderOtherOrderNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var otherOrder = await host.CreateOrder();
        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value, Carrier = "UPS" });

        (await host.Store.Shipments.Save(shipment with { OrderId = otherOrder.OrderId!.Value, Carrier = "USPS" })).BeNotFound();

        var read = (await host.Store.Shipments.Get(shipment.ShipmentId!.Value)).BeOk().Value;
        read.OrderId.Be(order.OrderId!.Value);
        read.Carrier.Be("UPS");
        (await host.Store.Shipments.List(otherOrder.OrderId!.Value)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task UpdateNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();

        (await host.Store.Shipments.Save(new ShipmentRecord { ShipmentId = long.MaxValue, OrderId = order.OrderId!.Value })).BeNotFound();
        (await host.Store.Shipments.List(order.OrderId!.Value)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task UnknownOrderThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Shipments.Save(new ShipmentRecord { OrderId = long.MaxValue }));
    }

    [Fact]
    public async Task InvalidRecordThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Shipments.Save(null!));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Shipments.Save(new ShipmentRecord { OrderId = 0 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Shipments.Save(new ShipmentRecord { OrderId = 1, Status = (ShipmentStatus)99 }));
    }

    [Fact]
    public async Task GetNotFound()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Shipments.Get(long.MaxValue)).BeNotFound();
    }

    [Fact]
    public async Task ListOrderedByCreation()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var otherOrder = await host.CreateOrder();
        long orderId = order.OrderId!.Value;

        var first = await host.SaveShipment(new ShipmentRecord { OrderId = orderId, Carrier = "UPS" });
        var second = await host.SaveShipment(new ShipmentRecord { OrderId = orderId, Carrier = "USPS" });
        await host.SaveShipment(new ShipmentRecord { OrderId = otherOrder.OrderId!.Value });

        var list = (await host.Store.Shipments.List(orderId)).BeOk().Value;
        list.Count.Be(2);
        Normalize(list[0]).Be(Normalize(first));
        Normalize(list[1]).Be(Normalize(second));
    }

    [Fact]
    public async Task ListEmpty()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();

        (await host.Store.Shipments.List(order.OrderId!.Value)).BeOk().Value.Count.Be(0);
        (await host.Store.Shipments.List(long.MaxValue)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task AddItem()
    {
        using var host = new TestHost(_outputHelper);
        var (order, orderItem) = await CreateOrderWithItem(host, quantity: 3);
        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value });

        var result = (await host.Store.Shipments.AddItem(shipment.ShipmentId!.Value, orderItem.OrderItemId, 2, "{\"box\":1}")).BeOk().Value;

        result.ShipmentId.Be(shipment.ShipmentId);
        result.Items.Count.Be(1);
        var item = result.Items[0];
        (item.ShipmentItemId > 0).BeTrue();
        NormalizeItem(item).Be(new ShipmentItemRecord
        {
            ShipmentItemId = item.ShipmentItemId,
            ShipmentId = shipment.ShipmentId!.Value,
            OrderItemId = orderItem.OrderItemId,
            Sku = orderItem.Sku,
            ProductName = orderItem.ProductName,
            Size = orderItem.Size,
            Color = orderItem.Color,
            Quantity = 2,
            JsonData = "{\"box\":1}",
        });

        AssertShipment((await host.Store.Shipments.Get(shipment.ShipmentId!.Value)).BeOk().Value, result);
        (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value.Items[0].ShippedQty.Be(2);
    }

    [Fact]
    public async Task AddItemsAcrossPartialShipments()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant1 = await host.CreateVariant(product.ProductId!.Value);
        var variant2 = await host.CreateVariant(product.ProductId!.Value);
        var order = await host.CreateOrder();
        long orderId = order.OrderId!.Value;
        (await host.Store.Orders.AddItem(orderId, variant1.VariantId!.Value, 3)).BeOk();
        var items = (await host.Store.Orders.AddItem(orderId, variant2.VariantId!.Value, 1)).BeOk().Value.Items;

        var shipment1 = await host.SaveShipment(new ShipmentRecord { OrderId = orderId });
        var shipment2 = await host.SaveShipment(new ShipmentRecord { OrderId = orderId });

        (await host.Store.Shipments.AddItem(shipment1.ShipmentId!.Value, items[0].OrderItemId, 1)).BeOk();
        var result1 = (await host.Store.Shipments.AddItem(shipment1.ShipmentId!.Value, items[1].OrderItemId, 1)).BeOk().Value;
        var result2 = (await host.Store.Shipments.AddItem(shipment2.ShipmentId!.Value, items[0].OrderItemId, 2)).BeOk().Value;

        result1.Items.Select(x => x.OrderItemId).SequenceEqual([items[0].OrderItemId, items[1].OrderItemId]).BeTrue();
        result2.Items.Select(x => x.OrderItemId).SequenceEqual([items[0].OrderItemId]).BeTrue();

        var orderItems = (await host.Store.Orders.Get(orderId)).BeOk().Value.Items;
        orderItems[0].ShippedQty.Be(3);
        orderItems[1].ShippedQty.Be(1);

        // Fully shipped, nothing left to add
        (await host.Store.Shipments.AddItem(shipment2.ShipmentId!.Value, items[1].OrderItemId, 1)).BeConflict();
    }

    [Fact]
    public async Task AddItemExceedsOrderedQuantityConflict()
    {
        using var host = new TestHost(_outputHelper);
        var (order, orderItem) = await CreateOrderWithItem(host, quantity: 2);
        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value });

        (await host.Store.Shipments.AddItem(shipment.ShipmentId!.Value, orderItem.OrderItemId, 3)).BeConflict();

        (await host.Store.Shipments.Get(shipment.ShipmentId!.Value)).BeOk().Value.Items.Count.Be(0);
        (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value.Items[0].ShippedQty.Be(0);
    }

    [Fact]
    public async Task AddSameItemTwiceToShipmentThrows()
    {
        using var host = new TestHost(_outputHelper);
        var (order, orderItem) = await CreateOrderWithItem(host, quantity: 5);
        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value });
        (await host.Store.Shipments.AddItem(shipment.ShipmentId!.Value, orderItem.OrderItemId, 1)).BeOk();

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Shipments.AddItem(shipment.ShipmentId!.Value, orderItem.OrderItemId, 1));

        (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value.Items[0].ShippedQty.Be(1);
    }

    [Fact]
    public async Task AddItemFromOtherOrderNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var (_, orderItem) = await CreateOrderWithItem(host, quantity: 1);
        var otherOrder = await host.CreateOrder();
        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = otherOrder.OrderId!.Value });

        (await host.Store.Shipments.AddItem(shipment.ShipmentId!.Value, orderItem.OrderItemId, 1)).BeNotFound();
    }

    [Fact]
    public async Task AddItemUnknownShipmentOrItemNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var (order, orderItem) = await CreateOrderWithItem(host, quantity: 1);
        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value });

        (await host.Store.Shipments.AddItem(long.MaxValue, orderItem.OrderItemId, 1)).BeNotFound();
        (await host.Store.Shipments.AddItem(shipment.ShipmentId!.Value, long.MaxValue, 1)).BeNotFound();
    }

    [Fact]
    public async Task AddItemInvalidQuantityThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Shipments.AddItem(1, 1, 0));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Shipments.AddItem(1, 1, -1));
    }

    [Fact]
    public async Task AddTrackingEvent()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value });
        var eventUtc = new DateTime(2025, 1, 15, 10, 30, 45, 123, DateTimeKind.Utc);
        var record = new TrackingEventRecord
        {
            ShipmentId = shipment.ShipmentId!.Value,
            StatusCode = "in_transit",
            Description = "Departed facility",
            Location = "Seattle, WA",
            EventUtc = eventUtc,
            JsonData = "{\"scan\":42}",
        };

        var result = (await host.Store.Shipments.AddTrackingEvent(record)).BeOk().Value;

        result.TrackingEventId.NotNull();
        (result.TrackingEventId > 0).BeTrue();
        Normalize(result).Be(record with { TrackingEventId = result.TrackingEventId });

        var events = (await host.Store.Shipments.Get(shipment.ShipmentId!.Value)).BeOk().Value.TrackingEvents;
        events.Count.Be(1);
        Normalize(events[0]).Be(Normalize(result));
    }

    [Fact]
    public async Task AddTrackingEventDefaultsEventUtc()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value });
        var record = new TrackingEventRecord { ShipmentId = shipment.ShipmentId!.Value, StatusCode = "label_created" };

        var result = (await host.Store.Shipments.AddTrackingEvent(record)).BeOk().Value;

        result.EventUtc.NotNull();
        Normalize(result).Be(record with { TrackingEventId = result.TrackingEventId, EventUtc = result.EventUtc });
    }

    [Fact]
    public async Task TrackingEventsOrderedByEventUtc()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value });
        long shipmentId = shipment.ShipmentId!.Value;
        var baseUtc = new DateTime(2025, 3, 1, 8, 0, 0, DateTimeKind.Utc);

        var delivered = (await host.Store.Shipments.AddTrackingEvent(new TrackingEventRecord { ShipmentId = shipmentId, StatusCode = "delivered", EventUtc = baseUtc.AddDays(2) })).BeOk().Value;
        var created = (await host.Store.Shipments.AddTrackingEvent(new TrackingEventRecord { ShipmentId = shipmentId, StatusCode = "label_created", EventUtc = baseUtc })).BeOk().Value;
        var transitA = (await host.Store.Shipments.AddTrackingEvent(new TrackingEventRecord { ShipmentId = shipmentId, StatusCode = "in_transit_a", EventUtc = baseUtc.AddDays(1) })).BeOk().Value;
        var transitB = (await host.Store.Shipments.AddTrackingEvent(new TrackingEventRecord { ShipmentId = shipmentId, StatusCode = "in_transit_b", EventUtc = baseUtc.AddDays(1) })).BeOk().Value;

        var events = (await host.Store.Shipments.Get(shipmentId)).BeOk().Value.TrackingEvents;
        events.Select(x => x.TrackingEventId).SequenceEqual([created.TrackingEventId, transitA.TrackingEventId, transitB.TrackingEventId, delivered.TrackingEventId]).BeTrue();
    }

    [Fact]
    public async Task AddTrackingEventUnknownShipmentThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Shipments.AddTrackingEvent(new TrackingEventRecord { ShipmentId = long.MaxValue, StatusCode = "lost" }));
    }

    [Fact]
    public async Task AddTrackingEventInvalidThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Shipments.AddTrackingEvent(null!));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Shipments.AddTrackingEvent(new TrackingEventRecord { ShipmentId = 0, StatusCode = "x" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Shipments.AddTrackingEvent(new TrackingEventRecord { ShipmentId = 1, StatusCode = "" }));
    }

    [Fact]
    public async Task DeleteCascadesItemsAndEvents()
    {
        using var host = new TestHost(_outputHelper);
        var (order, orderItem) = await CreateOrderWithItem(host, quantity: 2);
        var keep = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value });
        var remove = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value });
        (await host.Store.Shipments.AddItem(remove.ShipmentId!.Value, orderItem.OrderItemId, 2)).BeOk();
        (await host.Store.Shipments.AddTrackingEvent(new TrackingEventRecord { ShipmentId = remove.ShipmentId!.Value, StatusCode = "label_created" })).BeOk();
        (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value.Items[0].ShippedQty.Be(2);

        (await host.Store.Shipments.Delete(remove.ShipmentId!.Value)).BeOk();

        (await host.Store.Shipments.Get(remove.ShipmentId!.Value)).BeNotFound();
        (await host.Store.Shipments.List(order.OrderId!.Value)).BeOk().Value.Select(x => x.ShipmentId).SequenceEqual([keep.ShipmentId]).BeTrue();

        var orderRead = (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value;
        orderRead.Items.Count.Be(1);
        orderRead.Items[0].ShippedQty.Be(0);

        // Quantity is available again for another shipment
        (await host.Store.Shipments.AddItem(keep.ShipmentId!.Value, orderItem.OrderItemId, 2)).BeOk();
    }

    [Fact]
    public async Task DeleteNotFoundIsOk()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = order.OrderId!.Value });

        (await host.Store.Shipments.Delete(shipment.ShipmentId!.Value)).BeOk();
        (await host.Store.Shipments.Delete(shipment.ShipmentId!.Value)).BeOk();
        (await host.Store.Shipments.Delete(long.MaxValue)).BeOk();
    }

    private static async Task<(OrderRecord Order, OrderItemRecord Item)> CreateOrderWithItem(TestHost host, int quantity)
    {
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: quantity);
        var order = await host.CreateOrder();
        var result = (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, quantity)).BeOk().Value;
        return (result, result.Items.Single());
    }

    private static void AssertShipment(ShipmentRecord actual, ShipmentRecord expected)
    {
        Normalize(actual).Be(Normalize(expected));

        actual.Items.Count.Be(expected.Items.Count);
        for (int i = 0; i < expected.Items.Count; i++) NormalizeItem(actual.Items[i]).Be(NormalizeItem(expected.Items[i]));

        actual.TrackingEvents.Count.Be(expected.TrackingEvents.Count);
        for (int i = 0; i < expected.TrackingEvents.Count; i++) Normalize(actual.TrackingEvents[i]).Be(Normalize(expected.TrackingEvents[i]));
    }

    // Items and TrackingEvents are lists (reference equality), compare them separately
    private static ShipmentRecord Normalize(ShipmentRecord record) => record with { CreatedUtc = default, ModifiedUtc = default, Items = [], TrackingEvents = [] };

    private static ShipmentItemRecord NormalizeItem(ShipmentItemRecord record) => record with { CreatedUtc = default };

    private static TrackingEventRecord Normalize(TrackingEventRecord record) => record with { CreatedUtc = default };
}
