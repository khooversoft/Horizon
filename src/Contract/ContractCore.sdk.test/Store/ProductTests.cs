using ContractCore.sdk.test.Application;
using Microsoft.Data.SqlClient;
using Toolbox.Tools;

namespace ContractCore.sdk.test.Store;

public class ProductTests
{
    private readonly ITestOutputHelper _outputHelper;
    public ProductTests(ITestOutputHelper outputHelper) => _outputHelper = outputHelper;

    [Fact]
    public async Task CreateAndGet()
    {
        using var host = new TestHost(_outputHelper);
        var record = new ProductRecord
        {
            ProductKey = TestHost.Unique("product"),
            Name = "T-Shirt",
            Description = "Cotton t-shirt",
            BasePriceCents = 1999,
            CurrencyCode = "EUR",
            Status = ProductStatus.Active,
            JsonData = "{\"brand\":\"acme\"}",
        };

        long productId = (await host.Store.Products.Save(record)).BeOk().Value;
        (productId > 0).BeTrue();

        var expected = record with { ProductId = productId };
        Normalize((await host.Store.Products.Get(productId)).BeOk().Value).Be(expected);
        Normalize((await host.Store.Products.Get(record.ProductKey)).BeOk().Value).Be(expected);
    }

    [Fact]
    public async Task CreateWithDefaults()
    {
        using var host = new TestHost(_outputHelper);
        var record = new ProductRecord { ProductKey = TestHost.Unique("product"), Name = "Defaults" };

        long productId = (await host.Store.Products.Save(record)).BeOk().Value;

        var product = (await host.Store.Products.Get(productId)).BeOk().Value;
        product.Status.Be(ProductStatus.Draft);
        product.CurrencyCode.Be("USD");
        product.BasePriceCents.Be(0);
        product.Description.BeNull();
        product.JsonData.BeNull();
    }

    [Fact]
    public async Task Update()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct(status: ProductStatus.Draft);

        var updated = product with
        {
            ProductKey = TestHost.Unique("product-updated"),
            Name = "Updated",
            Description = null,
            BasePriceCents = 3100,
            CurrencyCode = "CAD",
            Status = ProductStatus.Archived,
            JsonData = "{\"season\":\"fall\"}",
        };

        (await host.Store.Products.Save(updated)).BeOk().Value.Be(product.ProductId!.Value);

        Normalize((await host.Store.Products.Get(product.ProductId!.Value)).BeOk().Value).Be(Normalize(updated));
        (await host.Store.Products.Get(product.ProductKey)).BeNotFound();
    }

    [Fact]
    public async Task UpdateNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var record = new ProductRecord { ProductId = long.MaxValue, ProductKey = TestHost.Unique("product"), Name = "Missing" };

        (await host.Store.Products.Save(record)).BeNotFound();
        (await host.Store.Products.Get(record.ProductKey)).BeNotFound();
    }

    [Fact]
    public async Task DuplicateProductKeyThrows()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Products.Save(new ProductRecord { ProductKey = product.ProductKey, Name = "Duplicate" }));
    }

    [Fact]
    public async Task InvalidJsonDataThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Products.Save(new ProductRecord { ProductKey = TestHost.Unique("product"), Name = "Bad json", JsonData = "{" }));
    }

    [Fact]
    public async Task InvalidRecordThrows()
    {
        using var host = new TestHost(_outputHelper);
        string key = TestHost.Unique("product");

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Products.Save(null!));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Products.Save(new ProductRecord { ProductKey = "", Name = "Name" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Products.Save(new ProductRecord { ProductKey = key, Name = "" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Products.Save(new ProductRecord { ProductKey = key, Name = "Name", BasePriceCents = -1 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Products.Save(new ProductRecord { ProductKey = key, Name = "Name", CurrencyCode = "" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Products.Save(new ProductRecord { ProductKey = key, Name = "Name", Status = (ProductStatus)99 }));

        (await host.Store.Products.Get(key)).BeNotFound();
    }

    [Fact]
    public async Task GetNotFound()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Products.Get(long.MaxValue)).BeNotFound();
        (await host.Store.Products.Get(TestHost.Unique("product"))).BeNotFound();
        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Products.Get(""));
    }

    [Fact]
    public async Task ListOrderedByName()
    {
        using var host = new TestHost(_outputHelper);
        string id = Guid.NewGuid().ToString("N");
        var second = await host.CreateProduct(name: $"List B {id}");
        var first = await host.CreateProduct(name: $"List A {id}");

        var list = (await TestHost.ReadAll<ProductRecord>((offset, pageSize) => host.Store.Products.List(null, offset, pageSize))).ToList();

        int firstIndex = list.FindIndex(x => x.ProductId == first.ProductId);
        int secondIndex = list.FindIndex(x => x.ProductId == second.ProductId);
        (firstIndex >= 0).BeTrue();
        (secondIndex > firstIndex).BeTrue();
        Normalize(list[firstIndex]).Be(Normalize(first));
    }

    [Fact]
    public async Task ListByStatus()
    {
        using var host = new TestHost(_outputHelper);
        var draft = await host.CreateProduct(status: ProductStatus.Draft);
        var active = await host.CreateProduct(status: ProductStatus.Active);
        var archived = await host.CreateProduct(status: ProductStatus.Archived);

        foreach (var status in Enum.GetValues<ProductStatus>())
        {
            var list = await TestHost.ReadAll<ProductRecord>((offset, pageSize) => host.Store.Products.List(status, offset, pageSize));

            list.All(x => x.Status == status).BeTrue();
            list.Any(x => x.ProductId == draft.ProductId).Be(status == ProductStatus.Draft);
            list.Any(x => x.ProductId == active.ProductId).Be(status == ProductStatus.Active);
            list.Any(x => x.ProductId == archived.ProductId).Be(status == ProductStatus.Archived);
        }
    }

    [Fact]
    public async Task ListPageSize()
    {
        using var host = new TestHost(_outputHelper);
        await host.CreateProduct();
        await host.CreateProduct();

        (await host.Store.Products.List(pageSize: 1)).BeOk().Value.Count.Be(1);
        (await host.Store.Products.List(pageSize: 2)).BeOk().Value.Count.Be(2);
    }

    [Theory]
    [InlineData(-1, 100)]
    [InlineData(0, 0)]
    [InlineData(0, 501)]
    public async Task ListInvalidPagination(int offset, int pageSize)
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Products.List(null, offset, pageSize)).BeBadRequest();
    }

    [Fact]
    public async Task DeleteById()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();

        (await host.Store.Products.Delete(product.ProductId!.Value)).BeOk();
        (await host.Store.Products.Get(product.ProductId!.Value)).BeNotFound();
    }

    [Fact]
    public async Task DeleteByKey()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();

        (await host.Store.Products.Delete(product.ProductKey)).BeOk();
        (await host.Store.Products.Get(product.ProductKey)).BeNotFound();
    }

    [Fact]
    public async Task DeleteNotFoundIsOk()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Products.Delete(long.MaxValue)).BeOk();
        (await host.Store.Products.Delete(TestHost.Unique("product"))).BeOk();
        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Products.Delete(""));
    }

    [Fact]
    public async Task DeleteRemovesVariantsAndImageLinksButKeepsImages()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var productImage = await host.CreateProductImage(product.ProductId!.Value);
        var variantImage = await host.CreateVariantImage(variant.VariantId!.Value);

        (await host.Store.Products.Delete(product.ProductId!.Value)).BeOk();

        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeNotFound();
        (await host.Store.ProductImages.Get(productImage.ProductImageId!.Value)).BeNotFound();
        (await host.Store.VariantImages.Get(variantImage.VariantImageId!.Value)).BeNotFound();

        (await host.Store.Images.Get(productImage.ImageId)).BeOk();
        (await host.Store.Images.Get(variantImage.ImageId)).BeOk();
    }

    [Fact]
    public async Task DeleteWithOrderedVariantConflict()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var order = await host.CreateOrder();
        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 1)).BeOk();

        (await host.Store.Products.Delete(product.ProductId!.Value)).BeConflict();
        (await host.Store.Products.Delete(product.ProductKey)).BeConflict();

        (await host.Store.Products.Get(product.ProductId!.Value)).BeOk();
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk();
    }

    private static ProductRecord Normalize(ProductRecord record) => record with { CreatedUtc = default, ModifiedUtc = default };
}
