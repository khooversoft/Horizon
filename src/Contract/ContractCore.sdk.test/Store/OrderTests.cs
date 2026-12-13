using ContractCore.sdk.test.Application;
using Microsoft.Data.SqlClient;
using Toolbox.Tools;

namespace ContractCore.sdk.test.Store;

public class OrderTests
{
    private readonly ITestOutputHelper _outputHelper;
    public OrderTests(ITestOutputHelper outputHelper) => _outputHelper = outputHelper;

    [Fact]
    public async Task CreateGuestOrderWithDefaults()
    {
        using var host = new TestHost(_outputHelper);
        var record = new OrderRecord { Email = TestHost.UniqueEmail() };

        long orderId = (await host.Store.Orders.Save(record)).BeOk().Value;
        (orderId > 0).BeTrue();

        var read = (await host.Store.Orders.Get(orderId)).BeOk().Value;
        Normalize(read).Be(Normalize(record with { OrderId = orderId }));
        read.Status.Be(OrderStatus.Pending);
        read.CurrencyCode.Be("USD");
        read.TotalCents.Be(0);
        read.PlacedUtc.BeNull();
        read.Items.Count.Be(0);
    }

    [Fact]
    public async Task CreateMemberOrder()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var record = new OrderRecord
        {
            CustomerId = customer.CustomerId,
            Email = customer.Email,
            CurrencyCode = "CAD",
            ShippingCents = 700,
            TaxCents = 300,
            DiscountCents = 250,
            ShipName = "Member Customer",
            ShipLine1 = "100 King St",
            ShipLine2 = "Suite 200",
            ShipCity = "Toronto",
            ShipRegion = "ON",
            ShipPostalCode = "M5H 1A1",
            ShipCountryCode = "CA",
            JsonData = "{\"gift\":true}",
        };

        long orderId = (await host.Store.Orders.Save(record)).BeOk().Value;

        var read = (await host.Store.Orders.Get(orderId)).BeOk().Value;
        Normalize(read).Be(Normalize(record with { OrderId = orderId, TotalCents = 700 + 300 - 250 }));
    }

    [Fact]
    public async Task UpdatePendingOrder()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var order = await host.CreateOrder();

        var updated = order with
        {
            CustomerId = customer.CustomerId,
            Email = customer.Email,
            ShippingCents = 1000,
            TaxCents = 0,
            DiscountCents = 0,
            ShipName = "Updated Name",
            ShipLine2 = "Apt 5",
            ShipCity = "Portland",
            ShipRegion = "OR",
            ShipPostalCode = "97201",
            JsonData = "{\"note\":\"leave at door\"}",
        };

        (await host.Store.Orders.Save(updated)).BeOk().Value.Be(order.OrderId!.Value);

        var read = (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value;
        Normalize(read).Be(Normalize(updated with { TotalCents = 1000 }));
    }

    [Fact]
    public async Task UpdateKeepsSubtotalFromItems()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct(basePriceCents: 1000);
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var order = await host.CreateOrder();
        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 2)).BeOk();

        (await host.Store.Orders.Save(order with { ShippingCents = 0, TaxCents = 0, DiscountCents = 0, SubtotalCents = 0 })).BeOk();

        var read = (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value;
        read.SubtotalCents.Be(2000);
        read.TotalCents.Be(2000);
        read.Items.Count.Be(1);
    }

    [Fact]
    public async Task UpdateNonPendingOrderNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        (await host.Store.Orders.SetStatus(order.OrderId!.Value, OrderStatus.Paid)).BeOk();

        (await host.Store.Orders.Save(order with { ShipName = "Too late" })).BeNotFound();

        var read = (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value;
        read.ShipName.Be(order.ShipName);
        read.Status.Be(OrderStatus.Paid);
    }

    [Fact]
    public async Task UpdateNotFound()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Orders.Save(new OrderRecord { OrderId = long.MaxValue, Email = TestHost.UniqueEmail() })).BeNotFound();
    }

    [Fact]
    public async Task UnknownCustomerThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Orders.Save(new OrderRecord { CustomerId = long.MaxValue, Email = TestHost.UniqueEmail() }));
    }

    [Fact]
    public async Task InvalidJsonDataThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Orders.Save(new OrderRecord { Email = TestHost.UniqueEmail(), JsonData = "not-json" }));
    }

    [Fact]
    public async Task InvalidRecordThrows()
    {
        using var host = new TestHost(_outputHelper);
        var valid = new OrderRecord { Email = TestHost.UniqueEmail() };

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Orders.Save(null!));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Orders.Save(valid with { Email = "not-an-email" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Orders.Save(valid with { CurrencyCode = "" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Orders.Save(valid with { ShippingCents = -1 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Orders.Save(valid with { TaxCents = -1 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Orders.Save(valid with { DiscountCents = -1 }));
    }

    [Fact]
    public async Task GetNotFound()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Orders.Get(long.MaxValue)).BeNotFound();
    }

    [Fact]
    public async Task AddItemSnapshotsVariant()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct(basePriceCents: 1500, name: "Snapshot Shirt");
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 10, color: "Blue", size: "L");
        var order = await host.CreateOrder();

        var result = (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 3, "{\"engrave\":\"KH\"}")).BeOk().Value;

        result.OrderId.Be(order.OrderId);
        result.SubtotalCents.Be(4500);
        result.TotalCents.Be(4500 + 500 + 200 - 100);
        result.Items.Count.Be(1);

        var item = result.Items[0];
        (item.OrderItemId > 0).BeTrue();
        NormalizeItem(item).Be(new OrderItemRecord
        {
            OrderItemId = item.OrderItemId,
            OrderId = order.OrderId!.Value,
            VariantId = variant.VariantId!.Value,
            Sku = variant.Sku,
            ProductName = "Snapshot Shirt",
            Size = "L",
            Color = "Blue",
            UnitPriceCents = 1500,
            Quantity = 3,
            LineTotalCents = 4500,
            ShippedQty = 0,
            JsonData = "{\"engrave\":\"KH\"}",
        });

        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(7);

        var read = (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value;
        AssertOrder(read, result);
    }

    [Fact]
    public async Task AddItemSnapshotIsNotAffectedByLaterVariantChanges()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct(basePriceCents: 1000);
        var variant = await host.CreateVariant(product.ProductId!.Value, priceCents: 1200);
        var order = await host.CreateOrder();
        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 1)).BeOk();

        var current = (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value;
        (await host.Store.Variants.Save(current with { PriceCents = 9999, Color = "Changed" })).BeOk();

        var item = (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value.Items.Single();
        item.UnitPriceCents.Be(1200);
        item.Color.Be(variant.Color);
    }

    [Fact]
    public async Task AddMultipleItems()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct(basePriceCents: 1000);
        var variant1 = await host.CreateVariant(product.ProductId!.Value, priceCents: null);
        var variant2 = await host.CreateVariant(product.ProductId!.Value, priceCents: 2500);
        var order = await host.CreateOrder();
        long orderId = order.OrderId!.Value;

        (await host.Store.Orders.AddItem(orderId, variant1.VariantId!.Value, 2)).BeOk();
        var result = (await host.Store.Orders.AddItem(orderId, variant2.VariantId!.Value, 1)).BeOk().Value;

        result.SubtotalCents.Be(2 * 1000 + 2500);
        result.TotalCents.Be(4500 + 500 + 200 - 100);
        result.Items.Count.Be(2);
        result.Items[0].VariantId.Be(variant1.VariantId!.Value);
        result.Items[0].UnitPriceCents.Be(1000);
        result.Items[0].LineTotalCents.Be(2000);
        result.Items[1].VariantId.Be(variant2.VariantId!.Value);
        result.Items[1].UnitPriceCents.Be(2500);
        result.Items[1].LineTotalCents.Be(2500);
        (result.Items[0].OrderItemId < result.Items[1].OrderItemId).BeTrue();
    }

    [Fact]
    public async Task AddItemUsesAllStock()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 2);
        var order = await host.CreateOrder();

        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 2)).BeOk();
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(0);

        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 1)).BeConflict();
    }

    [Fact]
    public async Task AddItemInsufficientStockConflict()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 2);
        var order = await host.CreateOrder();

        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 3)).BeConflict();

        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(2);
        (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value.Items.Count.Be(0);
    }

    [Fact]
    public async Task AddItemInactiveVariantConflict()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value, status: VariantStatus.Inactive);
        var order = await host.CreateOrder();

        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 1)).BeConflict();
    }

    [Fact]
    public async Task AddItemUnknownVariantConflict()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();

        (await host.Store.Orders.AddItem(order.OrderId!.Value, long.MaxValue, 1)).BeConflict();
    }

    [Fact]
    public async Task AddItemUnknownOrderNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 5);

        (await host.Store.Orders.AddItem(long.MaxValue, variant.VariantId!.Value, 1)).BeNotFound();
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(5);
    }

    [Fact]
    public async Task AddItemNonPendingOrderNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 5);
        var order = await host.CreateOrder();
        (await host.Store.Orders.SetStatus(order.OrderId!.Value, OrderStatus.Paid)).BeOk();

        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 1)).BeNotFound();
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(5);
    }

    [Fact]
    public async Task AddItemInvalidQuantityThrows()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();

        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Orders.AddItem(order.OrderId!.Value, 1, 0));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Orders.AddItem(order.OrderId!.Value, 1, -1));
    }

    [Fact]
    public async Task SetStatusPaidSetsPlacedUtc()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct(basePriceCents: 1000);
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var order = await host.CreateOrder();
        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 1)).BeOk();

        var paid = (await host.Store.Orders.SetStatus(order.OrderId!.Value, OrderStatus.Paid)).BeOk().Value;
        paid.Status.Be(OrderStatus.Paid);
        paid.PlacedUtc.NotNull();
        paid.Items.Count.Be(1);

        var shipped = (await host.Store.Orders.SetStatus(order.OrderId!.Value, OrderStatus.Shipped)).BeOk().Value;
        shipped.Status.Be(OrderStatus.Shipped);
        shipped.PlacedUtc.Be(paid.PlacedUtc, "PlacedUtc is only set the first time an order is paid");

        AssertOrder((await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value, shipped);
    }

    [Fact]
    public async Task SetStatusThroughLifecycle()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        long orderId = order.OrderId!.Value;

        foreach (var status in new[] { OrderStatus.Paid, OrderStatus.PartiallyShipped, OrderStatus.Shipped, OrderStatus.Delivered, OrderStatus.Refunded })
        {
            (await host.Store.Orders.SetStatus(orderId, status)).BeOk().Value.Status.Be(status);
            (await host.Store.Orders.Get(orderId)).BeOk().Value.Status.Be(status);
        }

        var pending = await host.CreateOrder();
        var notPaid = (await host.Store.Orders.SetStatus(pending.OrderId!.Value, OrderStatus.Shipped)).BeOk().Value;
        notPaid.PlacedUtc.BeNull();
    }

    [Fact]
    public async Task CancelPendingOrderRestoresStock()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 10);
        var order = await host.CreateOrder();
        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 3)).BeOk();
        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 2)).BeOk();
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(5);

        var cancelled = (await host.Store.Orders.SetStatus(order.OrderId!.Value, OrderStatus.Cancelled)).BeOk().Value;
        cancelled.Status.Be(OrderStatus.Cancelled);
        cancelled.Items.Count.Be(2);

        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(10);
    }

    [Fact]
    public async Task CancelPaidOrderRestoresStock()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant1 = await host.CreateVariant(product.ProductId!.Value, stockQty: 10);
        var variant2 = await host.CreateVariant(product.ProductId!.Value, stockQty: 4);
        var order = await host.CreateOrder();
        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant1.VariantId!.Value, 6)).BeOk();
        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant2.VariantId!.Value, 4)).BeOk();
        (await host.Store.Orders.SetStatus(order.OrderId!.Value, OrderStatus.Paid)).BeOk();

        (await host.Store.Orders.SetStatus(order.OrderId!.Value, OrderStatus.Cancelled)).BeOk().Value.Status.Be(OrderStatus.Cancelled);

        (await host.Store.Variants.Get(variant1.VariantId!.Value)).BeOk().Value.StockQty.Be(10);
        (await host.Store.Variants.Get(variant2.VariantId!.Value)).BeOk().Value.StockQty.Be(4);
    }

    [Theory]
    [InlineData(OrderStatus.PartiallyShipped)]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Refunded)]
    public async Task CancelConflict(OrderStatus from)
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 10);
        var order = await host.CreateOrder();
        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 2)).BeOk();
        (await host.Store.Orders.SetStatus(order.OrderId!.Value, from)).BeOk();
        int stock = (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty;

        (await host.Store.Orders.SetStatus(order.OrderId!.Value, OrderStatus.Cancelled)).BeConflict();

        (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value.Status.Be(from);
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(stock);
    }

    [Fact]
    public async Task SetStatusNotFound()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Orders.SetStatus(long.MaxValue, OrderStatus.Paid)).BeNotFound();
        (await host.Store.Orders.SetStatus(long.MaxValue, OrderStatus.Cancelled)).BeNotFound();
    }

    [Fact]
    public async Task SetStatusInvalidThrows()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();

        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Orders.SetStatus(order.OrderId!.Value, (OrderStatus)99));
    }

    [Fact]
    public async Task ListByCustomerNewestFirst()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var other = await host.CreateCustomer();

        var order1 = await host.CreateOrder(customer.CustomerId, customer.Email);
        var order2 = await host.CreateOrder(customer.CustomerId, customer.Email);
        var order3 = await host.CreateOrder(customer.CustomerId, customer.Email);
        await host.CreateOrder(other.CustomerId, other.Email);

        var list = (await host.Store.Orders.List(customerId: customer.CustomerId)).BeOk().Value;
        list.Select(x => x.OrderId).SequenceEqual([order3.OrderId, order2.OrderId, order1.OrderId]).BeTrue();
        Normalize(list[0]).Be(Normalize(order3));
        list.All(x => x.Items.Count == 0).BeTrue("list does not return items");
    }

    [Fact]
    public async Task ListByEmail()
    {
        using var host = new TestHost(_outputHelper);
        string email = TestHost.UniqueEmail();

        var guest = await host.CreateOrder(email: email);
        var customer = await host.CreateCustomer();
        await host.CreateOrder(customer.CustomerId, customer.Email);

        var list = (await host.Store.Orders.List(email: email)).BeOk().Value;
        list.Count.Be(1);
        Normalize(list[0]).Be(Normalize(guest));
    }

    [Fact]
    public async Task ListByStatus()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();

        var pending = await host.CreateOrder(customer.CustomerId, customer.Email);
        var paid = await host.CreateOrder(customer.CustomerId, customer.Email);
        var cancelled = await host.CreateOrder(customer.CustomerId, customer.Email);
        (await host.Store.Orders.SetStatus(paid.OrderId!.Value, OrderStatus.Paid)).BeOk();
        (await host.Store.Orders.SetStatus(cancelled.OrderId!.Value, OrderStatus.Cancelled)).BeOk();

        var pendingList = (await host.Store.Orders.List(customerId: customer.CustomerId, status: OrderStatus.Pending)).BeOk().Value;
        pendingList.Select(x => x.OrderId).SequenceEqual([pending.OrderId]).BeTrue();

        var paidList = (await host.Store.Orders.List(customerId: customer.CustomerId, status: OrderStatus.Paid)).BeOk().Value;
        paidList.Select(x => x.OrderId).SequenceEqual([paid.OrderId]).BeTrue();

        var cancelledList = (await host.Store.Orders.List(email: customer.Email, status: OrderStatus.Cancelled)).BeOk().Value;
        cancelledList.Select(x => x.OrderId).SequenceEqual([cancelled.OrderId]).BeTrue();

        (await host.Store.Orders.List(customerId: customer.CustomerId, status: OrderStatus.Refunded)).BeOk().Value.Count.Be(0);

        var all = await TestHost.ReadAll((offset, size) => host.Store.Orders.List(status: OrderStatus.Paid, offset: offset, pageSize: size));
        all.Any(x => x.OrderId == paid.OrderId).BeTrue();
        all.All(x => x.Status == OrderStatus.Paid).BeTrue();
    }

    [Fact]
    public async Task ListPaging()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var orders = new List<OrderRecord>();
        for (int i = 0; i < 5; i++) orders.Add(await host.CreateOrder(customer.CustomerId, customer.Email));

        long?[] newestFirst = orders.Select(x => x.OrderId).Reverse().ToArray();

        var page1 = (await host.Store.Orders.List(customerId: customer.CustomerId, offset: 0, pageSize: 2)).BeOk().Value;
        var page2 = (await host.Store.Orders.List(customerId: customer.CustomerId, offset: 2, pageSize: 2)).BeOk().Value;
        var page3 = (await host.Store.Orders.List(customerId: customer.CustomerId, offset: 4, pageSize: 2)).BeOk().Value;
        var page4 = (await host.Store.Orders.List(customerId: customer.CustomerId, offset: 6, pageSize: 2)).BeOk().Value;

        page1.Select(x => x.OrderId).SequenceEqual(newestFirst[0..2]).BeTrue();
        page2.Select(x => x.OrderId).SequenceEqual(newestFirst[2..4]).BeTrue();
        page3.Select(x => x.OrderId).SequenceEqual(newestFirst[4..5]).BeTrue();
        page4.Count.Be(0);

        (await host.Store.Orders.List(offset: 0, pageSize: 1)).BeOk().Value.Count.Be(1);
        (await host.Store.Orders.List(offset: 0, pageSize: 500)).BeOk();
    }

    [Fact]
    public async Task ListInvalidPaginationBadRequest()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Orders.List(offset: -1)).BeBadRequest();
        (await host.Store.Orders.List(pageSize: 0)).BeBadRequest();
        (await host.Store.Orders.List(pageSize: 501)).BeBadRequest();
    }

    [Fact]
    public async Task ListEmpty()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();

        (await host.Store.Orders.List(customerId: customer.CustomerId)).BeOk().Value.Count.Be(0);
        (await host.Store.Orders.List(email: TestHost.UniqueEmail())).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task DeletePendingOrderRestoresStockAndCascades()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 10);
        var order = await host.CreateOrder();
        long orderId = order.OrderId!.Value;

        var withItem = (await host.Store.Orders.AddItem(orderId, variant.VariantId!.Value, 4)).BeOk().Value;
        var payment = await host.SavePayment(new PaymentRecord { OrderId = orderId, Provider = "stripe", AmountCents = 100 });
        var shipment = await host.SaveShipment(new ShipmentRecord { OrderId = orderId, Carrier = "UPS" });
        (await host.Store.Shipments.AddItem(shipment.ShipmentId!.Value, withItem.Items[0].OrderItemId, 2)).BeOk();
        (await host.Store.Shipments.AddTrackingEvent(new TrackingEventRecord { ShipmentId = shipment.ShipmentId!.Value, StatusCode = "label_created" })).BeOk();
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(6);

        (await host.Store.Orders.Delete(orderId)).BeOk();

        (await host.Store.Orders.Get(orderId)).BeNotFound();
        (await host.Store.Payments.Get(payment.PaymentId!.Value)).BeNotFound();
        (await host.Store.Shipments.Get(shipment.ShipmentId!.Value)).BeNotFound();
        (await host.Store.Payments.List(orderId)).BeOk().Value.Count.Be(0);
        (await host.Store.Shipments.List(orderId)).BeOk().Value.Count.Be(0);
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(10);

        // Variant is no longer referenced by an order, so it can now be deleted
        (await host.Store.Variants.Delete(variant.VariantId!.Value)).BeOk();
    }

    [Fact]
    public async Task DeleteCancelledOrderDoesNotRestoreStockTwice()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 10);
        var order = await host.CreateOrder();
        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 3)).BeOk();
        (await host.Store.Orders.SetStatus(order.OrderId!.Value, OrderStatus.Cancelled)).BeOk();
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(10);

        (await host.Store.Orders.Delete(order.OrderId!.Value)).BeOk();

        (await host.Store.Orders.Get(order.OrderId!.Value)).BeNotFound();
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(10);
    }

    [Theory]
    [InlineData(OrderStatus.Paid)]
    [InlineData(OrderStatus.PartiallyShipped)]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Refunded)]
    public async Task DeleteConflict(OrderStatus status)
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        (await host.Store.Orders.SetStatus(order.OrderId!.Value, status)).BeOk();

        (await host.Store.Orders.Delete(order.OrderId!.Value)).BeConflict();
        (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk();
    }

    [Fact]
    public async Task DeleteNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();

        (await host.Store.Orders.Delete(order.OrderId!.Value)).BeOk();
        (await host.Store.Orders.Delete(order.OrderId!.Value)).BeNotFound();
        (await host.Store.Orders.Delete(long.MaxValue)).BeNotFound();
    }

    private static void AssertOrder(OrderRecord actual, OrderRecord expected)
    {
        Normalize(actual).Be(Normalize(expected));
        actual.Items.Count.Be(expected.Items.Count);
        for (int i = 0; i < expected.Items.Count; i++) NormalizeItem(actual.Items[i]).Be(NormalizeItem(expected.Items[i]));
    }

    // Items is a list (reference equality), compare it separately
    private static OrderRecord Normalize(OrderRecord record) => record with { CreatedUtc = default, ModifiedUtc = default, Items = [] };

    private static OrderItemRecord NormalizeItem(OrderItemRecord record) => record with { CreatedUtc = default };
}
