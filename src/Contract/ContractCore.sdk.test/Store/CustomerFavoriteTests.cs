using ContractCore.sdk.test.Application;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using Toolbox.Data;
using Toolbox.Tools;

namespace ContractCore.sdk.test.Store;

public class CustomerFavoriteTests
{
    private readonly ITestOutputHelper _outputHelper;
    public CustomerFavoriteTests(ITestOutputHelper outputHelper) => _outputHelper = outputHelper;

    [Fact]
    public void ConstructorNullArgumentsThrow()
    {
        var client = new SqlClient<CustomerFavoriteEntity>(new SqlOption { ConnectionString = TestHost.ConnectionString }, NullLogger<SqlClient>.Instance);

        Verify.Throws<ArgumentNullException>(() => new CustomerFavoriteEntity(null!, NullLogger<CustomerFavoriteEntity>.Instance));
        Verify.Throws<ArgumentNullException>(() => new CustomerFavoriteEntity(client, null!));
    }

    [Fact]
    public async Task SaveAndGet()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var product = await host.CreateProduct();

        var record = new CustomerFavoriteRecord { CustomerId = customer.CustomerId!.Value, ProductKey = product.ProductKey };
        long customerFavoriteId = (await host.Store.CustomerFavorites.Save(record)).BeOk().Value;
        (customerFavoriteId > 0).BeTrue();

        (await host.Store.CustomerFavorites.Get(record.CustomerId, record.ProductKey)).BeOk().Value
            .Be(record with { CustomerFavoriteId = customerFavoriteId });
    }

    [Fact]
    public async Task SaveExistingReturnsNoId()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var product = await host.CreateProduct();
        var favorite = await host.SaveCustomerFavorite(customer.CustomerId!.Value, product.ProductKey);

        (await host.Store.CustomerFavorites.Save(favorite with { CustomerFavoriteId = 0 })).BeNotFound();

        var list = (await host.Store.CustomerFavorites.List(favorite.CustomerId)).BeOk().Value;
        list.Count.Be(1);
        list[0].Be(favorite);
    }

    [Fact]
    public async Task SameProductForDifferentCustomers()
    {
        using var host = new TestHost(_outputHelper);
        var customer1 = await host.CreateCustomer();
        var customer2 = await host.CreateCustomer();
        var product = await host.CreateProduct();

        var favorite1 = await host.SaveCustomerFavorite(customer1.CustomerId!.Value, product.ProductKey);
        var favorite2 = await host.SaveCustomerFavorite(customer2.CustomerId!.Value, product.ProductKey);

        favorite1.CustomerFavoriteId.NotBe(favorite2.CustomerFavoriteId);
        favorite1.CustomerId.Be(customer1.CustomerId!.Value);
        favorite2.CustomerId.Be(customer2.CustomerId!.Value);
    }

    [Fact]
    public async Task UnknownCustomerOrProductThrows()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var product = await host.CreateProduct();

        await Verify.ThrowsAsync<SqlException>(() => host.Store.CustomerFavorites.Save(new CustomerFavoriteRecord { CustomerId = customer.CustomerId!.Value, ProductKey = TestHost.Unique("product") }));
        await Verify.ThrowsAsync<SqlException>(() => host.Store.CustomerFavorites.Save(new CustomerFavoriteRecord { CustomerId = long.MaxValue, ProductKey = product.ProductKey }));
    }

    [Fact]
    public async Task InvalidRecordThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.CustomerFavorites.Save(null!));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.CustomerFavorites.Save(new CustomerFavoriteRecord { CustomerId = 0, ProductKey = "product" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.CustomerFavorites.Save(new CustomerFavoriteRecord { CustomerId = -1, ProductKey = "product" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.CustomerFavorites.Save(new CustomerFavoriteRecord { CustomerId = 1, ProductKey = "" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.CustomerFavorites.Save(new CustomerFavoriteRecord { CustomerId = 1, ProductKey = null! }));
    }

    [Fact]
    public async Task GetNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var product = await host.CreateProduct();
        await host.SaveCustomerFavorite(customer.CustomerId!.Value, product.ProductKey);

        (await host.Store.CustomerFavorites.Get(customer.CustomerId!.Value, TestHost.Unique("product"))).BeNotFound();
        (await host.Store.CustomerFavorites.Get(long.MaxValue, product.ProductKey)).BeNotFound();
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public async Task GetEmptyProductKeyThrows(string? productKey)
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.CustomerFavorites.Get(1, productKey!));
    }

    [Fact]
    public async Task ListOrderedByProductKey()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var otherCustomer = await host.CreateCustomer();
        long customerId = customer.CustomerId!.Value;
        string id = Guid.NewGuid().ToString("N");
        var productB = await CreateProduct(host, $"favorite-b-{id}");
        var productA = await CreateProduct(host, $"favorite-a-{id}");

        var second = await host.SaveCustomerFavorite(customerId, productB.ProductKey);
        var first = await host.SaveCustomerFavorite(customerId, productA.ProductKey);
        await host.SaveCustomerFavorite(otherCustomer.CustomerId!.Value, productA.ProductKey);

        var list = (await host.Store.CustomerFavorites.List(customerId)).BeOk().Value;
        list.Count.Be(2);
        list[0].Be(first);
        list[1].Be(second);
    }

    [Fact]
    public async Task ListPaging()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        long customerId = customer.CustomerId!.Value;
        string id = Guid.NewGuid().ToString("N");

        var favorites = new List<CustomerFavoriteRecord>();
        foreach (var key in new[] { "a", "b", "c" })
        {
            var product = await CreateProduct(host, $"favorite-{key}-{id}");
            favorites.Add(await host.SaveCustomerFavorite(customerId, product.ProductKey));
        }

        var page1 = (await host.Store.CustomerFavorites.List(customerId, 0, 2)).BeOk().Value;
        page1.Count.Be(2);
        page1[0].Be(favorites[0]);
        page1[1].Be(favorites[1]);

        var page2 = (await host.Store.CustomerFavorites.List(customerId, 2, 2)).BeOk().Value;
        page2.Count.Be(1);
        page2[0].Be(favorites[2]);

        (await host.Store.CustomerFavorites.List(customerId, 3, 2)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task ListEmpty()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();

        (await host.Store.CustomerFavorites.List(customer.CustomerId!.Value)).BeOk().Value.Count.Be(0);
        (await host.Store.CustomerFavorites.List(long.MaxValue)).BeOk().Value.Count.Be(0);
    }

    [Theory]
    [InlineData(-1, 100)]
    [InlineData(0, 0)]
    [InlineData(0, 501)]
    public async Task ListInvalidPagination(int offset, int pageSize)
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();

        (await host.Store.CustomerFavorites.List(customer.CustomerId!.Value, offset, pageSize)).BeBadRequest();
    }

    [Fact]
    public async Task DeleteRemovesOnlyFavorite()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        long customerId = customer.CustomerId!.Value;
        var keepProduct = await host.CreateProduct();
        var removeProduct = await host.CreateProduct();
        var keep = await host.SaveCustomerFavorite(customerId, keepProduct.ProductKey);
        await host.SaveCustomerFavorite(customerId, removeProduct.ProductKey);

        (await host.Store.CustomerFavorites.Delete(customerId, removeProduct.ProductKey)).BeOk();

        (await host.Store.CustomerFavorites.Get(customerId, removeProduct.ProductKey)).BeNotFound();
        (await host.Store.Products.Get(removeProduct.ProductKey)).BeOk();
        (await host.Store.Customers.Get(customerId)).BeOk();

        var list = (await host.Store.CustomerFavorites.List(customerId)).BeOk().Value;
        list.Count.Be(1);
        list[0].Be(keep);
    }

    [Fact]
    public async Task DeleteMissingIsOk()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var product = await host.CreateProduct();
        await host.SaveCustomerFavorite(customer.CustomerId!.Value, product.ProductKey);

        (await host.Store.CustomerFavorites.Delete(customer.CustomerId!.Value, product.ProductKey)).BeOk();
        (await host.Store.CustomerFavorites.Delete(customer.CustomerId!.Value, product.ProductKey)).BeOk();
        (await host.Store.CustomerFavorites.Delete(long.MaxValue, TestHost.Unique("product"))).BeOk();
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public async Task DeleteEmptyProductKeyThrows(string? productKey)
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.CustomerFavorites.Delete(1, productKey!));
    }

    [Fact]
    public async Task SaveAfterDeleteCreatesNewFavorite()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var product = await host.CreateProduct();
        var favorite = await host.SaveCustomerFavorite(customer.CustomerId!.Value, product.ProductKey);

        (await host.Store.CustomerFavorites.Delete(favorite.CustomerId, favorite.ProductKey)).BeOk();

        var recreated = await host.SaveCustomerFavorite(favorite.CustomerId, favorite.ProductKey);
        recreated.CustomerFavoriteId.NotBe(favorite.CustomerFavoriteId);
    }

    [Fact]
    public async Task DeleteCustomerCascades()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var product = await host.CreateProduct();
        await host.SaveCustomerFavorite(customer.CustomerId!.Value, product.ProductKey);

        (await host.Store.Customers.Delete(customer.CustomerId!.Value)).BeOk();

        (await host.Store.CustomerFavorites.Get(customer.CustomerId!.Value, product.ProductKey)).BeNotFound();
        (await host.Store.CustomerFavorites.List(customer.CustomerId!.Value)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task DeleteProductCascades()
    {
        using var host = new TestHost(_outputHelper);
        var customer = await host.CreateCustomer();
        var product = await host.CreateProduct();
        await host.SaveCustomerFavorite(customer.CustomerId!.Value, product.ProductKey);

        (await host.Store.Products.Delete(product.ProductId!.Value)).BeOk();

        (await host.Store.CustomerFavorites.Get(customer.CustomerId!.Value, product.ProductKey)).BeNotFound();
        (await host.Store.CustomerFavorites.List(customer.CustomerId!.Value)).BeOk().Value.Count.Be(0);
    }

    private static Task<ProductRecord> CreateProduct(TestHost host, string productKey) => host.SaveProduct(new ProductRecord
    {
        ProductKey = productKey,
        Name = "Favorite Product",
        BasePriceCents = 1000,
        Status = ProductStatus.Active,
    });
}
