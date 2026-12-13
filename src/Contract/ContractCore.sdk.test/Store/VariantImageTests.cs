using ContractCore.sdk.test.Application;
using Microsoft.Data.SqlClient;
using Toolbox.Tools;

namespace ContractCore.sdk.test.Store;

public class VariantImageTests
{
    private readonly ITestOutputHelper _outputHelper;
    public VariantImageTests(ITestOutputHelper outputHelper) => _outputHelper = outputHelper;

    [Fact]
    public async Task CreateAndGet()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var image = await host.CreateImage();

        long variantImageId = (await host.Store.VariantImages.Save(new VariantImageRecord { VariantId = variant.VariantId!.Value, ImageId = image.ImageId!.Value })).BeOk().Value;
        (variantImageId > 0).BeTrue();

        var read = (await host.Store.VariantImages.Get(variantImageId)).BeOk().Value;
        read.Be(new VariantImageRecord
        {
            VariantImageId = variantImageId,
            VariantId = variant.VariantId!.Value,
            VariantKey = variant.VariantKey,
            ProductId = product.ProductId!.Value,
            ProductKey = product.ProductKey,
            ImageId = image.ImageId!.Value,
            ImageKey = image.ImageKey,
            DatalakePath = image.DatalakePath,
            ContentType = image.ContentType,
            AltText = image.AltText,
        });
    }

    [Fact]
    public async Task ImageSharedByProductAndVariant()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var image = await host.CreateImage();

        var productImage = await host.CreateProductImage(product.ProductId!.Value, image.ImageId);
        var variantImage = await host.CreateVariantImage(variant.VariantId!.Value, image.ImageId);

        productImage.ImageId.Be(image.ImageId!.Value);
        variantImage.ImageId.Be(image.ImageId!.Value);

        (await host.Store.ProductImages.List(product.ProductId!.Value)).BeOk().Value.Count.Be(1);
        (await host.Store.VariantImages.List(variant.VariantId!.Value)).BeOk().Value.Count.Be(1);
    }

    [Fact]
    public async Task UpdateRelinksImage()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var link = await host.CreateVariantImage(variant.VariantId!.Value);
        var newImage = await host.CreateImage();

        (await host.Store.VariantImages.Save(link with { ImageId = newImage.ImageId!.Value })).BeOk().Value.Be(link.VariantImageId!.Value);

        var read = (await host.Store.VariantImages.Get(link.VariantImageId!.Value)).BeOk().Value;
        read.VariantId.Be(variant.VariantId!.Value);
        read.ImageId.Be(newImage.ImageId!.Value);
        read.ImageKey.Be(newImage.ImageKey);
        read.DatalakePath.Be(newImage.DatalakePath);

        (await host.Store.Images.Get(link.ImageId)).BeOk();
    }

    [Fact]
    public async Task UpdateNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var image = await host.CreateImage();

        var record = new VariantImageRecord { VariantImageId = long.MaxValue, VariantId = variant.VariantId!.Value, ImageId = image.ImageId!.Value };
        (await host.Store.VariantImages.Save(record)).BeNotFound();
        (await host.Store.VariantImages.List(variant.VariantId!.Value)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task UpdateUnderOtherVariantNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var otherVariant = await host.CreateVariant(product.ProductId!.Value);
        var link = await host.CreateVariantImage(variant.VariantId!.Value);

        (await host.Store.VariantImages.Save(link with { VariantId = otherVariant.VariantId!.Value })).BeNotFound();

        (await host.Store.VariantImages.Get(link.VariantImageId!.Value)).BeOk().Value.VariantId.Be(variant.VariantId!.Value);
        (await host.Store.VariantImages.List(otherVariant.VariantId!.Value)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task UnknownVariantOrImageThrows()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var image = await host.CreateImage();

        await Verify.ThrowsAsync<SqlException>(() => host.Store.VariantImages.Save(new VariantImageRecord { VariantId = variant.VariantId!.Value, ImageId = long.MaxValue }));
        await Verify.ThrowsAsync<SqlException>(() => host.Store.VariantImages.Save(new VariantImageRecord { VariantId = long.MaxValue, ImageId = image.ImageId!.Value }));
    }

    [Fact]
    public async Task InvalidRecordThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.VariantImages.Save(null!));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.VariantImages.Save(new VariantImageRecord { VariantId = 0, ImageId = 1 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.VariantImages.Save(new VariantImageRecord { VariantId = 1, ImageId = 0 }));
    }

    [Fact]
    public async Task GetNotFound()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.VariantImages.Get(long.MaxValue)).BeNotFound();
    }

    [Fact]
    public async Task ListOrderedByVariantImageId()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var otherVariant = await host.CreateVariant(product.ProductId!.Value);
        long variantId = variant.VariantId!.Value;

        var first = await host.CreateVariantImage(variantId);
        var second = await host.CreateVariantImage(variantId);
        await host.CreateVariantImage(otherVariant.VariantId!.Value);

        var byId = (await host.Store.VariantImages.List(variantId)).BeOk().Value;
        byId.Count.Be(2);
        byId[0].Be(first);
        byId[1].Be(second);

        var byKey = (await host.Store.VariantImages.List(variant.VariantKey)).BeOk().Value;
        byKey.Count.Be(2);
        byKey[0].Be(first);
        byKey[1].Be(second);
    }

    [Fact]
    public async Task ListEmpty()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);

        (await host.Store.VariantImages.List(variant.VariantId!.Value)).BeOk().Value.Count.Be(0);
        (await host.Store.VariantImages.List(variant.VariantKey)).BeOk().Value.Count.Be(0);
        (await host.Store.VariantImages.List(TestHost.Unique("variant"))).BeOk().Value.Count.Be(0);
        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.VariantImages.List(""));
    }

    [Fact]
    public async Task DeleteRemovesOnlyLink()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var keep = await host.CreateVariantImage(variant.VariantId!.Value);
        var remove = await host.CreateVariantImage(variant.VariantId!.Value);

        (await host.Store.VariantImages.Delete(remove.VariantImageId!.Value)).BeOk();

        (await host.Store.VariantImages.Get(remove.VariantImageId!.Value)).BeNotFound();
        (await host.Store.Images.Get(remove.ImageId)).BeOk();

        var list = (await host.Store.VariantImages.List(variant.VariantId!.Value)).BeOk().Value;
        list.Count.Be(1);
        list[0].Be(keep);
    }

    [Fact]
    public async Task DeleteNotFoundIsOk()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var link = await host.CreateVariantImage(variant.VariantId!.Value);

        (await host.Store.VariantImages.Delete(link.VariantImageId!.Value)).BeOk();
        (await host.Store.VariantImages.Delete(link.VariantImageId!.Value)).BeOk();
        (await host.Store.VariantImages.Delete(long.MaxValue)).BeOk();
    }
}
