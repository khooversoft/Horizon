using ContractCore.sdk.test.Application;
using Microsoft.Data.SqlClient;
using Toolbox.Tools;

namespace ContractCore.sdk.test.Store;

public class ImageTests
{
    private readonly ITestOutputHelper _outputHelper;
    public ImageTests(ITestOutputHelper outputHelper) => _outputHelper = outputHelper;

    [Fact]
    public async Task CreateAndGet()
    {
        using var host = new TestHost(_outputHelper);
        var record = new ImageRecord
        {
            ImageKey = TestHost.Unique("image"),
            DatalakePath = TestHost.UniqueDatalakePath("image"),
            ContentType = "image/png",
            AltText = "Front view",
            JsonData = "{\"w\":800}",
        };

        long imageId = (await host.Store.Images.Save(record)).BeOk().Value;
        (imageId > 0).BeTrue();

        var expected = record with { ImageId = imageId };
        Normalize((await host.Store.Images.Get(imageId)).BeOk().Value).Be(expected);
        Normalize((await host.Store.Images.Get(record.ImageKey)).BeOk().Value).Be(expected);
    }

    [Fact]
    public async Task CreateWithRequiredFieldsOnly()
    {
        using var host = new TestHost(_outputHelper);
        var record = new ImageRecord { ImageKey = TestHost.Unique("image"), DatalakePath = TestHost.UniqueDatalakePath("image") };

        long imageId = (await host.Store.Images.Save(record)).BeOk().Value;

        Normalize((await host.Store.Images.Get(imageId)).BeOk().Value).Be(record with { ImageId = imageId });
    }

    [Fact]
    public async Task Update()
    {
        using var host = new TestHost(_outputHelper);
        var image = await host.CreateImage();

        var updated = image with
        {
            ImageKey = TestHost.Unique("image-updated"),
            DatalakePath = TestHost.UniqueDatalakePath("image/updated"),
            ContentType = "image/webp",
            AltText = "Updated",
            JsonData = "{\"h\":600}",
        };

        (await host.Store.Images.Save(updated)).BeOk().Value.Be(image.ImageId!.Value);

        Normalize((await host.Store.Images.Get(image.ImageId!.Value)).BeOk().Value).Be(Normalize(updated));
        (await host.Store.Images.Get(image.ImageKey)).BeNotFound();
    }

    [Fact]
    public async Task UpdateNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var record = new ImageRecord { ImageId = long.MaxValue, ImageKey = TestHost.Unique("image"), DatalakePath = TestHost.UniqueDatalakePath("missing") };

        (await host.Store.Images.Save(record)).BeNotFound();
        (await host.Store.Images.Get(record.ImageKey)).BeNotFound();
    }

    [Fact]
    public async Task DuplicateImageKeyThrows()
    {
        using var host = new TestHost(_outputHelper);
        var image = await host.CreateImage();

        var duplicate = new ImageRecord { ImageKey = image.ImageKey, DatalakePath = TestHost.UniqueDatalakePath("image") };
        await Verify.ThrowsAsync<SqlException>(() => host.Store.Images.Save(duplicate));
    }

    [Fact]
    public async Task DuplicateDatalakePathThrows()
    {
        using var host = new TestHost(_outputHelper);
        var image = await host.CreateImage();

        var duplicate = new ImageRecord { ImageKey = TestHost.Unique("image"), DatalakePath = image.DatalakePath };
        await Verify.ThrowsAsync<SqlException>(() => host.Store.Images.Save(duplicate));
    }

    [Fact]
    public async Task InvalidRecordThrows()
    {
        using var host = new TestHost(_outputHelper);
        string key = TestHost.Unique("image");
        string path = TestHost.UniqueDatalakePath("image");

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Images.Save(null!));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Images.Save(new ImageRecord { ImageKey = "", DatalakePath = path }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Images.Save(new ImageRecord { ImageKey = key, DatalakePath = "" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Images.Save(new ImageRecord { ImageKey = new string('k', ImageRecordTool.MaxImageKeyLength + 1), DatalakePath = path }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Images.Save(new ImageRecord { ImageKey = key, DatalakePath = new string('p', ImageRecordTool.MaxDatalakePathLength + 1) }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Images.Save(new ImageRecord { ImageKey = key, DatalakePath = path, ContentType = new string('c', ImageRecordTool.MaxContentTypeLength + 1) }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Images.Save(new ImageRecord { ImageKey = key, DatalakePath = path, AltText = new string('a', ImageRecordTool.MaxAltTextLength + 1) }));

        (await host.Store.Images.Get(key)).BeNotFound();
    }

    [Fact]
    public async Task MaxLengthFieldsAreAccepted()
    {
        using var host = new TestHost(_outputHelper);
        string id = Guid.NewGuid().ToString("N");
        var record = new ImageRecord
        {
            ImageKey = id.PadRight(ImageRecordTool.MaxImageKeyLength, 'k'),
            DatalakePath = id.PadRight(ImageRecordTool.MaxDatalakePathLength, 'p'),
            ContentType = new string('c', ImageRecordTool.MaxContentTypeLength),
            AltText = new string('a', ImageRecordTool.MaxAltTextLength),
        };

        long imageId = (await host.Store.Images.Save(record)).BeOk().Value;

        Normalize((await host.Store.Images.Get(imageId)).BeOk().Value).Be(record with { ImageId = imageId });
    }

    [Fact]
    public async Task GetNotFound()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Images.Get(long.MaxValue)).BeNotFound();
        (await host.Store.Images.Get(TestHost.Unique("image"))).BeNotFound();
        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Images.Get(""));
    }

    [Fact]
    public async Task ListOrderedByImageKey()
    {
        using var host = new TestHost(_outputHelper);
        string id = Guid.NewGuid().ToString("N");
        var second = await host.SaveImage(new ImageRecord { ImageKey = $"list-b-{id}", DatalakePath = TestHost.UniqueDatalakePath("list") });
        var first = await host.SaveImage(new ImageRecord { ImageKey = $"list-a-{id}", DatalakePath = TestHost.UniqueDatalakePath("list") });

        var list = (await TestHost.ReadAll<ImageRecord>((offset, pageSize) => host.Store.Images.List(offset, pageSize))).ToList();

        int firstIndex = list.FindIndex(x => x.ImageId == first.ImageId);
        int secondIndex = list.FindIndex(x => x.ImageId == second.ImageId);
        (firstIndex >= 0).BeTrue();
        (secondIndex > firstIndex).BeTrue();
        Normalize(list[firstIndex]).Be(Normalize(first));
    }

    [Fact]
    public async Task ListPageSize()
    {
        using var host = new TestHost(_outputHelper);
        await host.CreateImage();
        await host.CreateImage();

        (await host.Store.Images.List(0, 1)).BeOk().Value.Count.Be(1);
        (await host.Store.Images.List(0, 2)).BeOk().Value.Count.Be(2);
    }

    [Theory]
    [InlineData(-1, 100)]
    [InlineData(0, 0)]
    [InlineData(0, 501)]
    public async Task ListInvalidPagination(int offset, int pageSize)
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Images.List(offset, pageSize)).BeBadRequest();
    }

    [Fact]
    public async Task DeleteById()
    {
        using var host = new TestHost(_outputHelper);
        var image = await host.CreateImage();

        (await host.Store.Images.Delete(image.ImageId!.Value)).BeOk();
        (await host.Store.Images.Get(image.ImageId!.Value)).BeNotFound();
    }

    [Fact]
    public async Task DeleteByKey()
    {
        using var host = new TestHost(_outputHelper);
        var image = await host.CreateImage();

        (await host.Store.Images.Delete(image.ImageKey)).BeOk();
        (await host.Store.Images.Get(image.ImageKey)).BeNotFound();
    }

    [Fact]
    public async Task DeleteNotFoundIsOk()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Images.Delete(long.MaxValue)).BeOk();
        (await host.Store.Images.Delete(TestHost.Unique("image"))).BeOk();
        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Images.Delete(""));
    }

    [Fact]
    public async Task DeleteRemovesProductAndVariantLinks()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var image = await host.CreateImage();
        var keepImage = await host.CreateImage();

        var productImage = await host.CreateProductImage(product.ProductId!.Value, image.ImageId);
        var variantImage = await host.CreateVariantImage(variant.VariantId!.Value, image.ImageId);
        var keepProductImage = await host.CreateProductImage(product.ProductId!.Value, keepImage.ImageId);

        (await host.Store.Images.Delete(image.ImageId!.Value)).BeOk();

        (await host.Store.ProductImages.Get(productImage.ProductImageId!.Value)).BeNotFound();
        (await host.Store.VariantImages.Get(variantImage.VariantImageId!.Value)).BeNotFound();

        var productImages = (await host.Store.ProductImages.List(product.ProductId!.Value)).BeOk().Value;
        productImages.Count.Be(1);
        productImages[0].ProductImageId.Be(keepProductImage.ProductImageId);

        (await host.Store.Products.Get(product.ProductId!.Value)).BeOk();
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk();
    }

    private static ImageRecord Normalize(ImageRecord record) => record with { CreatedUtc = default, ModifiedUtc = default };
}
