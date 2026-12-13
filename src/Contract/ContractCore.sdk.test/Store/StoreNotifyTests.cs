using System.Collections.Concurrent;
using ContractCore.sdk.test.Application;
using Microsoft.Extensions.DependencyInjection;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk.test.Store;

public class StoreNotifyTests
{
    private readonly ITestOutputHelper _outputHelper;
    public StoreNotifyTests(ITestOutputHelper outputHelper) => _outputHelper = outputHelper;

    [Fact]
    public async Task SuccessAndFailureAreNotified()
    {
        var notify = new RecordingStoreNotify();
        using var host = new TestHost(_outputHelper, s => s.AddSingleton<IStoreNotify>(notify));

        var product = await host.CreateProduct();
        notify.Take().Be(new Notification(StatusCode.OK, "success"));

        (await host.Store.Products.Save(new ProductRecord { ProductId = long.MaxValue, ProductKey = TestHost.Unique("product"), Name = "Missing" })).BeNotFound();
        notify.Take().Be(new Notification(StatusCode.NotFound, "error"));

        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 1);
        notify.Take().Be(new Notification(StatusCode.OK, "success"));

        (await host.Store.Variants.AdjustStock(variant.VariantId!.Value, -2)).BeConflict();
        notify.Take().Be(new Notification(StatusCode.Conflict, "error"));

        var order = await host.CreateOrder();
        notify.Take().Be(new Notification(StatusCode.OK, "success"));

        (await host.Store.Orders.Delete(long.MaxValue)).BeNotFound();
        notify.Take().Be(new Notification(StatusCode.NotFound, "error"));

        (await host.Store.Orders.Delete(order.OrderId!.Value)).BeOk();
        notify.Take().Be(new Notification(StatusCode.OK, "success"));

        notify.Count.Be(0);
    }

    [Fact]
    public async Task ReadsAreNotNotified()
    {
        var notify = new RecordingStoreNotify();
        using var host = new TestHost(_outputHelper, s => s.AddSingleton<IStoreNotify>(notify));

        (await host.Store.Products.Get(long.MaxValue)).BeNotFound();
        (await host.Store.Orders.Get(long.MaxValue)).BeNotFound();
        (await host.Store.Customers.List()).BeOk();

        notify.Count.Be(0);
    }

    [Fact]
    public async Task CustomerFavoritesAreNotified()
    {
        var notify = new RecordingStoreNotify();
        using var host = new TestHost(_outputHelper, s => s.AddSingleton<IStoreNotify>(notify));

        var customer = await host.CreateCustomer();
        var product = await host.CreateProduct();
        notify.Take();
        notify.Take();

        var record = new CustomerFavoriteRecord { CustomerId = customer.CustomerId!.Value, ProductKey = product.ProductKey };
        (await host.Store.CustomerFavorites.Save(record)).BeOk();
        notify.Take().Be(new Notification(StatusCode.OK, "success"));

        (await host.Store.CustomerFavorites.Save(record)).BeNotFound();
        notify.Take().Be(new Notification(StatusCode.NotFound, "error"));

        (await host.Store.CustomerFavorites.Get(record.CustomerId, record.ProductKey)).BeOk();
        (await host.Store.CustomerFavorites.List(record.CustomerId)).BeOk();
        notify.Count.Be(0);

        (await host.Store.CustomerFavorites.Delete(record.CustomerId, record.ProductKey)).BeOk();
        notify.Take().Be(new Notification(StatusCode.OK, "success"));

        notify.Count.Be(0);
    }

    private sealed record Notification(StatusCode StatusCode, string Kind);

    private sealed class RecordingStoreNotify : IStoreNotify
    {
        private readonly ConcurrentQueue<Notification> _queue = new();

        public int Count => _queue.Count;

        public void Notify(Option option, string? success, string? error) => Record(option.StatusCode, success, error);
        public void Notify<T>(Option<T> option, string? success, string? error) => Record(option.StatusCode, success, error);

        public Notification Take()
        {
            _queue.TryDequeue(out var item).BeTrue("expected a notification");
            return item!;
        }

        private void Record(StatusCode statusCode, string? success, string? error)
        {
            success.NotEmpty();
            error.NotEmpty();
            _queue.Enqueue(new Notification(statusCode, statusCode == StatusCode.OK ? "success" : "error"));
        }
    }
}
