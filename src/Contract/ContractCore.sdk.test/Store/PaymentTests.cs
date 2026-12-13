using ContractCore.sdk.test.Application;
using Microsoft.Data.SqlClient;
using Toolbox.Tools;

namespace ContractCore.sdk.test.Store;

public class PaymentTests
{
    private readonly ITestOutputHelper _outputHelper;
    public PaymentTests(ITestOutputHelper outputHelper) => _outputHelper = outputHelper;

    [Fact]
    public async Task CreateWithDefaults()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var record = new PaymentRecord { OrderId = order.OrderId!.Value, Provider = "stripe", AmountCents = 2500 };

        long paymentId = (await host.Store.Payments.Save(record)).BeOk().Value;
        (paymentId > 0).BeTrue();

        var read = (await host.Store.Payments.Get(paymentId)).BeOk().Value;
        Normalize(read).Be(record with { PaymentId = paymentId });
        read.Status.Be(PaymentStatus.Pending);
        read.CurrencyCode.Be("USD");
        read.ProviderRef.BeNull();
    }

    [Fact]
    public async Task CreateAllFields()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var record = new PaymentRecord
        {
            OrderId = order.OrderId!.Value,
            Provider = "paypal",
            ProviderRef = TestHost.Unique("ref"),
            Status = PaymentStatus.Authorized,
            AmountCents = 0,
            CurrencyCode = "EUR",
            JsonData = "{\"card\":\"visa\"}",
        };

        long paymentId = (await host.Store.Payments.Save(record)).BeOk().Value;

        Normalize((await host.Store.Payments.Get(paymentId)).BeOk().Value).Be(record with { PaymentId = paymentId });
    }

    [Fact]
    public async Task Update()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var payment = await host.SavePayment(new PaymentRecord { OrderId = order.OrderId!.Value, Provider = "stripe", AmountCents = 1000 });

        foreach (var status in PaymentStatus.All)
        {
            var updated = payment with
            {
                ProviderRef = TestHost.Unique("ref"),
                Status = status,
                AmountCents = 1500,
                CurrencyCode = "CAD",
                JsonData = $"{{\"status\":\"{status}\"}}",
            };

            (await host.Store.Payments.Save(updated)).BeOk().Value.Be(payment.PaymentId!.Value);
            Normalize((await host.Store.Payments.Get(payment.PaymentId!.Value)).BeOk().Value).Be(Normalize(updated));
        }
    }

    [Fact]
    public async Task UpdateUnderOtherOrderNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var otherOrder = await host.CreateOrder();
        var payment = await host.SavePayment(new PaymentRecord { OrderId = order.OrderId!.Value, Provider = "stripe", AmountCents = 1000 });

        (await host.Store.Payments.Save(payment with { OrderId = otherOrder.OrderId!.Value, AmountCents = 1 })).BeNotFound();

        var read = (await host.Store.Payments.Get(payment.PaymentId!.Value)).BeOk().Value;
        read.OrderId.Be(order.OrderId!.Value);
        read.AmountCents.Be(1000);
        (await host.Store.Payments.List(otherOrder.OrderId!.Value)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task UpdateNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();

        (await host.Store.Payments.Save(new PaymentRecord { PaymentId = long.MaxValue, OrderId = order.OrderId!.Value, Provider = "stripe", AmountCents = 1 })).BeNotFound();
        (await host.Store.Payments.List(order.OrderId!.Value)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task DuplicateProviderRefThrows()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var otherOrder = await host.CreateOrder();
        string providerRef = TestHost.Unique("ref");
        await host.SavePayment(new PaymentRecord { OrderId = order.OrderId!.Value, Provider = "stripe", ProviderRef = providerRef, AmountCents = 1 });

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Payments.Save(new PaymentRecord { OrderId = otherOrder.OrderId!.Value, Provider = "stripe", ProviderRef = providerRef, AmountCents = 1 }));

        // Same reference is allowed for a different provider
        (await host.Store.Payments.Save(new PaymentRecord { OrderId = otherOrder.OrderId!.Value, Provider = "paypal", ProviderRef = providerRef, AmountCents = 1 })).BeOk();
    }

    [Fact]
    public async Task MultipleNullProviderRefsAllowed()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();

        (await host.Store.Payments.Save(new PaymentRecord { OrderId = order.OrderId!.Value, Provider = "stripe", AmountCents = 1 })).BeOk();
        (await host.Store.Payments.Save(new PaymentRecord { OrderId = order.OrderId!.Value, Provider = "stripe", AmountCents = 2 })).BeOk();

        (await host.Store.Payments.List(order.OrderId!.Value)).BeOk().Value.Count.Be(2);
    }

    [Fact]
    public async Task UnknownOrderThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Payments.Save(new PaymentRecord { OrderId = long.MaxValue, Provider = "stripe", AmountCents = 1 }));
    }

    [Fact]
    public async Task InvalidJsonDataThrows()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Payments.Save(new PaymentRecord { OrderId = order.OrderId!.Value, Provider = "stripe", AmountCents = 1, JsonData = "{bad" }));
    }

    [Fact]
    public async Task InvalidRecordThrows()
    {
        using var host = new TestHost(_outputHelper);
        var valid = new PaymentRecord { OrderId = 1, Provider = "stripe", AmountCents = 1 };

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Payments.Save(null!));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Payments.Save(valid with { OrderId = 0 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Payments.Save(valid with { Provider = "" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Payments.Save(valid with { Status = "unknown" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Payments.Save(valid with { AmountCents = -1 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Payments.Save(valid with { CurrencyCode = "" }));
    }

    [Fact]
    public async Task GetNotFound()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Payments.Get(long.MaxValue)).BeNotFound();
    }

    [Fact]
    public async Task ListOrderedByCreation()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var otherOrder = await host.CreateOrder();
        long orderId = order.OrderId!.Value;

        var first = await host.SavePayment(new PaymentRecord { OrderId = orderId, Provider = "stripe", AmountCents = 100, Status = PaymentStatus.Failed });
        var second = await host.SavePayment(new PaymentRecord { OrderId = orderId, Provider = "stripe", AmountCents = 200, Status = PaymentStatus.Captured });
        await host.SavePayment(new PaymentRecord { OrderId = otherOrder.OrderId!.Value, Provider = "stripe", AmountCents = 300 });

        var list = (await host.Store.Payments.List(orderId)).BeOk().Value;
        list.Count.Be(2);
        Normalize(list[0]).Be(Normalize(first));
        Normalize(list[1]).Be(Normalize(second));
    }

    [Fact]
    public async Task ListEmpty()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();

        (await host.Store.Payments.List(order.OrderId!.Value)).BeOk().Value.Count.Be(0);
        (await host.Store.Payments.List(long.MaxValue)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task Delete()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var keep = await host.SavePayment(new PaymentRecord { OrderId = order.OrderId!.Value, Provider = "stripe", AmountCents = 100 });
        var remove = await host.SavePayment(new PaymentRecord { OrderId = order.OrderId!.Value, Provider = "stripe", AmountCents = 200 });

        (await host.Store.Payments.Delete(remove.PaymentId!.Value)).BeOk();

        (await host.Store.Payments.Get(remove.PaymentId!.Value)).BeNotFound();
        var list = (await host.Store.Payments.List(order.OrderId!.Value)).BeOk().Value;
        list.Count.Be(1);
        list[0].PaymentId.Be(keep.PaymentId);
        (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk();
    }

    [Fact]
    public async Task DeleteNotFoundIsOk()
    {
        using var host = new TestHost(_outputHelper);
        var order = await host.CreateOrder();
        var payment = await host.SavePayment(new PaymentRecord { OrderId = order.OrderId!.Value, Provider = "stripe", AmountCents = 100 });

        (await host.Store.Payments.Delete(payment.PaymentId!.Value)).BeOk();
        (await host.Store.Payments.Delete(payment.PaymentId!.Value)).BeOk();
        (await host.Store.Payments.Delete(long.MaxValue)).BeOk();
    }

    private static PaymentRecord Normalize(PaymentRecord record) => record with { CreatedUtc = default, ModifiedUtc = default };
}
