using ContractCore.sdk.test.Application;
using Microsoft.Data.SqlClient;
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
        var image = await host.CreateImage();

        long productImageId = (await host.Store.ProductImages.Save(new ProductImageRecord { ProductId = product.ProductId!.Value, ImageId = image.ImageId!.Value })).BeOk().Value;
        (productImageId > 0).BeTrue();

        var read = (await host.Store.ProductImages.Get(productImageId)).BeOk().Value;
        read.Be(new ProductImageRecord
        {
            ProductImageId = productImageId,
            ProductId = product.ProductId!.Value,
            ProductKey = product.ProductKey,
            ImageId = image.ImageId!.Value,
            ImageKey = image.ImageKey,
            ImageBlobPath = image.DatalakePath,
            ContentType = image.ContentType,
            AltText = image.AltText,
        });
    }

    [Fact]
    public async Task ImageSharedByProducts()
    {
        using var host = new TestHost(_outputHelper);
        var product1 = await host.CreateProduct();
        var product2 = await host.CreateProduct();
        var image = await host.CreateImage();

        var link1 = await host.CreateProductImage(product1.ProductId!.Value, image.ImageId);
        var link2 = await host.CreateProductImage(product2.ProductId!.Value, image.ImageId);

        link1.ProductImageId.NotBe(link2.ProductImageId);
        link1.ImageId.Be(image.ImageId!.Value);
        link2.ImageId.Be(image.ImageId!.Value);
    }

    [Fact]
    public async Task UpdateRelinksImage()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var link = await host.CreateProductImage(product.ProductId!.Value);
        var newImage = await host.CreateImage();

        (await host.Store.ProductImages.Save(link with { ImageId = newImage.ImageId!.Value })).BeOk().Value.Be(link.ProductImageId!.Value);

        var read = (await host.Store.ProductImages.Get(link.ProductImageId!.Value)).BeOk().Value;
        read.ProductId.Be(product.ProductId!.Value);
        read.ImageId.Be(newImage.ImageId!.Value);
        read.ImageKey.Be(newImage.ImageKey);
        read.ImageBlobPath.Be(newImage.DatalakePath);

        (await host.Store.Images.Get(link.ImageId)).BeOk();
    }

    [Fact]
    public async Task UpdateNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var image = await host.CreateImage();

        var record = new ProductImageRecord { ProductImageId = long.MaxValue, ProductId = product.ProductId!.Value, ImageId = image.ImageId!.Value };
        (await host.Store.ProductImages.Save(record)).BeNotFound();
        (await host.Store.ProductImages.List(product.ProductId!.Value)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task UpdateUnderOtherProductNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var otherProduct = await host.CreateProduct();
        var link = await host.CreateProductImage(product.ProductId!.Value);

        (await host.Store.ProductImages.Save(link with { ProductId = otherProduct.ProductId!.Value })).BeNotFound();

        (await host.Store.ProductImages.Get(link.ProductImageId!.Value)).BeOk().Value.ProductId.Be(product.ProductId!.Value);
        (await host.Store.ProductImages.List(otherProduct.ProductId!.Value)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task UnknownProductOrImageThrows()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var image = await host.CreateImage();

        await Verify.ThrowsAsync<SqlException>(() => host.Store.ProductImages.Save(new ProductImageRecord { ProductId = product.ProductId!.Value, ImageId = long.MaxValue }));
        await Verify.ThrowsAsync<SqlException>(() => host.Store.ProductImages.Save(new ProductImageRecord { ProductId = long.MaxValue, ImageId = image.ImageId!.Value }));
    }

    [Fact]
    public async Task InvalidRecordThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.ProductImages.Save(null!));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.ProductImages.Save(new ProductImageRecord { ProductId = 0, ImageId = 1 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.ProductImages.Save(new ProductImageRecord { ProductId = 1, ImageId = 0 }));
    }

    [Fact]
    public async Task GetNotFound()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.ProductImages.Get(long.MaxValue)).BeNotFound();
    }

    [Fact]
    public async Task ListOrderedByProductImageId()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var otherProduct = await host.CreateProduct();
        long productId = product.ProductId!.Value;

        var first = await host.CreateProductImage(productId);
        var second = await host.CreateProductImage(productId);
        await host.CreateProductImage(otherProduct.ProductId!.Value);

        var byId = (await host.Store.ProductImages.List(productId)).BeOk().Value;
        byId.Count.Be(2);
        byId[0].Be(first);
        byId[1].Be(second);

        var byKey = (await host.Store.ProductImages.List(product.ProductKey)).BeOk().Value;
        byKey.Count.Be(2);
        byKey[0].Be(first);
        byKey[1].Be(second);
    }

    [Fact]
    public async Task ListEmpty()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();

        (await host.Store.ProductImages.List(product.ProductId!.Value)).BeOk().Value.Count.Be(0);
        (await host.Store.ProductImages.List(product.ProductKey)).BeOk().Value.Count.Be(0);
        (await host.Store.ProductImages.List(TestHost.Unique("product"))).BeOk().Value.Count.Be(0);
        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.ProductImages.List(""));
    }

    [Fact]
    public async Task DeleteRemovesOnlyLink()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var keep = await host.CreateProductImage(product.ProductId!.Value);
        var remove = await host.CreateProductImage(product.ProductId!.Value);

        (await host.Store.ProductImages.Delete(remove.ProductImageId!.Value)).BeOk();

        (await host.Store.ProductImages.Get(remove.ProductImageId!.Value)).BeNotFound();
        (await host.Store.Images.Get(remove.ImageId)).BeOk();

        var list = (await host.Store.ProductImages.List(product.ProductId!.Value)).BeOk().Value;
        list.Count.Be(1);
        list[0].Be(keep);
    }

    [Fact]
    public async Task DeleteNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var link = await host.CreateProductImage(product.ProductId!.Value);

        (await host.Store.ProductImages.Delete(link.ProductImageId!.Value)).BeOk();
        (await host.Store.ProductImages.Delete(link.ProductImageId!.Value)).BeNotFound();
        (await host.Store.ProductImages.Delete(long.MaxValue)).BeNotFound();
    }
}
