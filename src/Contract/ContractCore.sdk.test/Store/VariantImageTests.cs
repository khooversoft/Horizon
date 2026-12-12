using ContractCore.sdk.test.Application;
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
        var image = await host.CreateVariantImage(variant.VariantId!.Value, sortOrder: 1);

        image.VariantImageId.NotNull();
        image.VariantId.Be(variant.VariantId!.Value);
        image.ProductId.Be(product.ProductId!.Value);
        image.DatalakePath.StartsWith($"catalog/variant/{variant.VariantId}/").BeTrue();
        image.ContentType.Be("image/jpeg");
        image.AltText.Be("Test variant image");
        image.SortOrder.Be(1);

        var read = (await host.Store.VariantImages.Get(image.VariantImageId!.Value)).BeOk().Value;
        read.Be(image);
    }

    [Fact]
    public async Task VariantWithNoImages()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);

        var list = (await host.Store.VariantImages.List(variant.VariantId!.Value)).BeOk().Value;
        list.Count.Be(0);
    }

    [Fact]
    public async Task ListOrderedBySortOrder()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        long variantId = variant.VariantId!.Value;

        var second = await host.CreateVariantImage(variantId, sortOrder: 2);
        var first = await host.CreateVariantImage(variantId, sortOrder: 1);

        var list = (await host.Store.VariantImages.List(variantId)).BeOk().Value;
        list.Select(x => x.VariantImageId).SequenceEqual([first.VariantImageId, second.VariantImageId]).BeTrue();
        list.All(x => x.VariantId == variantId).BeTrue();

        var otherVariant = await host.CreateVariant(product.ProductId!.Value);
        (await host.Store.VariantImages.List(otherVariant.VariantId!.Value)).BeOk().Value.Count.Be(0);
    }

    [Fact]
    public async Task ProductAndVariantImagesAreIndependent()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);

        var productImage = await host.CreateProductImage(product.ProductId!.Value);
        var variantImage = await host.CreateVariantImage(variant.VariantId!.Value);

        var productImages = (await host.Store.ProductImages.List(product.ProductId!.Value)).BeOk().Value;
        productImages.Count.Be(1);
        productImages[0].ProductImageId.Be(productImage.ProductImageId);

        var variantImages = (await host.Store.VariantImages.List(variant.VariantId!.Value)).BeOk().Value;
        variantImages.Count.Be(1);
        variantImages[0].VariantImageId.Be(variantImage.VariantImageId);
    }

    [Fact]
    public async Task Update()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var image = await host.CreateVariantImage(variant.VariantId!.Value);

        string newPath = TestHost.UniqueDatalakePath("variant/updated");
        var updated = image with { DatalakePath = newPath, ContentType = "image/webp", AltText = "Updated", SortOrder = 4, JsonData = "{\"h\":600}" };
        var result = (await host.Store.VariantImages.Save(updated)).BeOk().Value;

        result.VariantImageId.Be(image.VariantImageId);
        result.DatalakePath.Be(newPath);
        result.ContentType.Be("image/webp");
        result.AltText.Be("Updated");
        result.SortOrder.Be(4);
        result.JsonData.Be("{\"h\":600}");
        result.CreatedUtc.Be(image.CreatedUtc);
    }

    [Fact]
    public async Task UpdateNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);

        var record = new VariantImageRecord { VariantImageId = long.MaxValue, VariantId = variant.VariantId!.Value, DatalakePath = TestHost.UniqueDatalakePath("missing") };
        (await host.Store.VariantImages.Save(record)).BeNotFound();
    }

    [Fact]
    public async Task UpdateUnderOtherVariantNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var otherVariant = await host.CreateVariant(product.ProductId!.Value);
        var image = await host.CreateVariantImage(variant.VariantId!.Value);

        (await host.Store.VariantImages.Save(image with { VariantId = otherVariant.VariantId!.Value })).BeNotFound();
        (await host.Store.VariantImages.Get(image.VariantImageId!.Value)).BeOk().Value.VariantId.Be(variant.VariantId!.Value);
    }

    [Fact]
    public async Task Delete()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var keep = await host.CreateVariantImage(variant.VariantId!.Value, sortOrder: 0);
        var remove = await host.CreateVariantImage(variant.VariantId!.Value, sortOrder: 1);

        var deleted = (await host.Store.VariantImages.Delete(remove.VariantImageId!.Value)).BeOk().Value;
        deleted.VariantImageId.Be(remove.VariantImageId);
        deleted.DatalakePath.Be(remove.DatalakePath);

        (await host.Store.VariantImages.Get(remove.VariantImageId!.Value)).BeNotFound();
        (await host.Store.VariantImages.Delete(remove.VariantImageId!.Value)).BeNotFound();

        var list = (await host.Store.VariantImages.List(variant.VariantId!.Value)).BeOk().Value;
        list.Count.Be(1);
        list[0].VariantImageId.Be(keep.VariantImageId);
    }

    [Fact]
    public async Task GetNotFound()
    {
        using var host = new TestHost(_outputHelper);
        (await host.Store.VariantImages.Get(long.MaxValue)).BeNotFound();
    }

    [Fact]
    public async Task InvalidRecordThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.VariantImages.Save(new VariantImageRecord { VariantId = 0, DatalakePath = "a.jpg" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.VariantImages.Save(new VariantImageRecord { VariantId = 1, DatalakePath = "" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.VariantImages.Save(new VariantImageRecord { VariantId = 1, DatalakePath = "a.jpg", SortOrder = -1 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.VariantImages.Save(new VariantImageRecord { VariantId = 1, DatalakePath = new string('a', ImageRecordTool.MaxDatalakePathLength + 1) }));
    }
}
