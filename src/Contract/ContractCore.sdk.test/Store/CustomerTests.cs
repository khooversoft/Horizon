using ContractCore.sdk.test.Application;
using Microsoft.Data.SqlClient;
using Toolbox.Tools;

namespace ContractCore.sdk.test.Store;

public class CustomerTests
{
    private readonly ITestOutputHelper _outputHelper;
    public CustomerTests(ITestOutputHelper outputHelper) => _outputHelper = outputHelper;

    [Fact]
    public async Task CreateAndGet()
    {
        using var host = new TestHost(_outputHelper);
        var record = new CustomerRecord
        {
            Email = TestHost.UniqueEmail(),
            FirstName = "Jane",
            LastName = "Doe",
            Phone = "555-0101",
            JsonData = "{\"tier\":\"gold\"}",
        };

        long customerId = (await host.Store.Customers.Save(record)).BeOk().Value;
        (customerId > 0).BeTrue();

        var expected = record with { CustomerId = customerId };
        Normalize((await host.Store.Customers.Get(customerId)).BeOk().Value).Be(expected);
        Normalize((await host.Store.Customers.Get(record.Email)).BeOk().Value).Be(expected);
    }

    [Fact]
    public async Task CreateWithOnlyEmail()
    {
        using var host = new TestHost(_outputHelper);
        var record = new CustomerRecord { Email = TestHost.UniqueEmail() };

        long customerId = (await host.Store.Customers.Save(record)).BeOk().Value;

        Normalize((await host.Store.Customers.Get(customerId)).BeOk().Value).Be(record with { CustomerId = customerId });
    }

    [Fact]
    public async Task Update()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();

        var updated = customer with
        {
            Email = TestHost.UniqueEmail(),
            FirstName = "Updated",
            LastName = "Name",
            Phone = null,
            JsonData = "{\"vip\":true}",
        };

        (await host.Store.Customers.Save(updated)).BeOk().Value.Be(customer.CustomerId!.Value);

        Normalize((await host.Store.Customers.Get(customer.CustomerId!.Value)).BeOk().Value).Be(Normalize(updated));
        (await host.Store.Customers.Get(customer.Email)).BeNotFound();
    }

    [Fact]
    public async Task UpdateNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var record = new CustomerRecord { CustomerId = long.MaxValue, Email = TestHost.UniqueEmail() };

        (await host.Store.Customers.Save(record)).BeNotFound();
        (await host.Store.Customers.Get(record.Email)).BeNotFound();
    }

    [Fact]
    public async Task DuplicateEmailThrows()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Customers.Save(new CustomerRecord { Email = customer.Email }));
    }

    [Fact]
    public async Task InvalidJsonDataThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Customers.Save(new CustomerRecord { Email = TestHost.UniqueEmail(), JsonData = "not json" }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public async Task InvalidRecordThrows(string email)
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Customers.Save(new CustomerRecord { Email = email }));
    }

    [Fact]
    public async Task NullRecordThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Customers.Save(null!));
    }

    [Fact]
    public async Task GetNotFound()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Customers.Get(long.MaxValue)).BeNotFound();
        (await host.Store.Customers.Get(TestHost.UniqueEmail())).BeNotFound();
    }

    [Fact]
    public async Task GetEmptyEmailThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Customers.Get(""));
    }

    [Fact]
    public async Task ListOrderedByEmail()
    {
        using var host = new TestHost(_outputHelper);
        string id = Guid.NewGuid().ToString("N");
        var second = await host.SaveCustomer(new CustomerRecord { Email = $"list-b-{id}@example.com" });
        var first = await host.SaveCustomer(new CustomerRecord { Email = $"list-a-{id}@example.com" });

        var list = await TestHost.ReadAll<CustomerRecord>((offset, pageSize) => host.Store.Customers.List(offset, pageSize));

        int firstIndex = list.ToList().FindIndex(x => x.CustomerId == first.CustomerId);
        int secondIndex = list.ToList().FindIndex(x => x.CustomerId == second.CustomerId);
        (firstIndex >= 0).BeTrue();
        (secondIndex > firstIndex).BeTrue();
        Normalize(list[firstIndex]).Be(Normalize(first));
    }

    [Fact]
    public async Task ListPageSize()
    {
        using var host = new TestHost(_outputHelper);
        await host.CreateCustomer();
        await host.CreateCustomer();

        (await host.Store.Customers.List(0, 1)).BeOk().Value.Count.Be(1);
        (await host.Store.Customers.List(0, 2)).BeOk().Value.Count.Be(2);
    }

    [Theory]
    [InlineData(-1, 100)]
    [InlineData(0, 0)]
    [InlineData(0, 501)]
    public async Task ListInvalidPagination(int offset, int pageSize)
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Customers.List(offset, pageSize)).BeBadRequest();
    }

    [Fact]
    public async Task DeleteById()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();

        (await host.Store.Customers.Delete(customer.CustomerId!.Value)).BeOk();
        (await host.Store.Customers.Get(customer.CustomerId!.Value)).BeNotFound();
        (await host.Store.Customers.Delete(customer.CustomerId!.Value)).BeNotFound();
    }

    [Fact]
    public async Task DeleteByEmail()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();

        (await host.Store.Customers.Delete(customer.Email)).BeOk();
        (await host.Store.Customers.Get(customer.Email)).BeNotFound();
        (await host.Store.Customers.Delete(customer.Email)).BeNotFound();
    }

    [Fact]
    public async Task DeleteEmptyEmailThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Customers.Delete(""));
    }

    [Fact]
    public async Task DeleteRetainsOrdersAsGuestOrders()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var order = await host.CreateOrder(customer.CustomerId, customer.Email);

        (await host.Store.Customers.Delete(customer.CustomerId!.Value)).BeOk();

        var guestOrder = (await host.Store.Orders.Get(order.OrderId!.Value)).BeOk().Value;
        guestOrder.CustomerId.BeNull();
        guestOrder.Email.Be(customer.Email);
    }

    private static CustomerRecord Normalize(CustomerRecord record) => record with { CreatedUtc = default, ModifiedUtc = default };
}
