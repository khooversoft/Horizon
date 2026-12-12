using ContractCore.sdk.test.Application;
using Toolbox.Tools;

namespace ContractCore.sdk.test.Store;

public class ProductImageTests
{
    private readonly ITestOutputHelper _outputHelper;
    public ProductImageTests(ITestOutputHelper outputHelper) => _outputHelper = outputHelper;

    [Fact]
    public async Task CreateAndGet()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var image = await host.CreateProductImage(product.ProductId!.Value, sortOrder: 2);

        image.ProductImageId.NotNull();
        image.ProductId.Be(product.ProductId!.Value);
        image.DatalakePath.StartsWith($"catalog/product/{product.ProductId}/").BeTrue();
        image.ContentType.Be("image/jpeg");
        image.AltText.Be("Test product image");
        image.SortOrder.Be(2);

        var read = (await host.Store.ProductImages.Get(image.ProductImageId!.Value)).BeOk().Value;
        read.Be(image);
    }

    [Fact]
    public async Task ProductWithNoImages()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();

        var list = (await host.Store.ProductImages.List(product.ProductId!.Value)).BeOk().Value;
        list.Count.Be(0);
    }

    [Fact]
    public async Task ListOrderedBySortOrder()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        long productId = product.ProductId!.Value;

        var third = await host.CreateProductImage(productId, sortOrder: 3);
        var first = await host.CreateProductImage(productId, sortOrder: 1);
        var second = await host.CreateProductImage(productId, sortOrder: 2);

        var list = (await host.Store.ProductImages.List(productId)).BeOk().Value;
        list.Select(x => x.ProductImageId).SequenceEqual([first.ProductImageId, second.ProductImageId, third.ProductImageId]).BeTrue();
        list.All(x => x.ProductId == productId).BeTrue();

        var otherProduct = await host.CreateProduct();
        (await host.Store.ProductImages.List(otherProduct.ProductId!.Value)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task Update()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var image = await host.CreateProductImage(product.ProductId!.Value);

        string newPath = TestHost.UniqueDatalakePath("product/updated");
        var updated = image with { DatalakePath = newPath, ContentType = "image/png", AltText = "Updated", SortOrder = 5, JsonData = "{\"w\":800}" };
        var result = (await host.Store.ProductImages.Save(updated)).BeOk().Value;

        result.ProductImageId.Be(image.ProductImageId);
        result.DatalakePath.Be(newPath);
        result.ContentType.Be("image/png");
        result.AltText.Be("Updated");
        result.SortOrder.Be(5);
        result.JsonData.Be("{\"w\":800}");
        result.CreatedUtc.Be(image.CreatedUtc);
    }

    [Fact]
    public async Task UpdateNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();

        var record = new ProductImageRecord { ProductImageId = long.MaxValue, ProductId = product.ProductId!.Value, DatalakePath = TestHost.UniqueDatalakePath("missing") };
        (await host.Store.ProductImages.Save(record)).BeNotFound();
    }

    [Fact]
    public async Task UpdateUnderOtherProductNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var otherProduct = await host.CreateProduct();
        var image = await host.CreateProductImage(product.ProductId!.Value);

        (await host.Store.ProductImages.Save(image with { ProductId = otherProduct.ProductId!.Value })).BeNotFound();
        (await host.Store.ProductImages.Get(image.ProductImageId!.Value)).BeOk().Value.ProductId.Be(product.ProductId!.Value);
    }

    [Fact]
    public async Task Delete()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var keep = await host.CreateProductImage(product.ProductId!.Value, sortOrder: 0);
        var remove = await host.CreateProductImage(product.ProductId!.Value, sortOrder: 1);

        var deleted = (await host.Store.ProductImages.Delete(remove.ProductImageId!.Value)).BeOk().Value;
        deleted.ProductImageId.Be(remove.ProductImageId);
        deleted.DatalakePath.Be(remove.DatalakePath);

        (await host.Store.ProductImages.Get(remove.ProductImageId!.Value)).BeNotFound();
        (await host.Store.ProductImages.Delete(remove.ProductImageId!.Value)).BeNotFound();

        var list = (await host.Store.ProductImages.List(product.ProductId!.Value)).BeOk().Value;
        list.Count.Be(1);
        list[0].ProductImageId.Be(keep.ProductImageId);
    }

    [Fact]
    public async Task GetNotFound()
    {
        using var host = new TestHost(_outputHelper);
        (await host.Store.ProductImages.Get(long.MaxValue)).BeNotFound();
    }

    [Fact]
    public async Task InvalidRecordThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.ProductImages.Save(new ProductImageRecord { ProductId = 0, DatalakePath = "a.jpg" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.ProductImages.Save(new ProductImageRecord { ProductId = 1, DatalakePath = "" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.ProductImages.Save(new ProductImageRecord { ProductId = 1, DatalakePath = "a.jpg", SortOrder = -1 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.ProductImages.Save(new ProductImageRecord { ProductId = 1, DatalakePath = new string('a', ImageRecordTool.MaxDatalakePathLength + 1) }));
    }
}
