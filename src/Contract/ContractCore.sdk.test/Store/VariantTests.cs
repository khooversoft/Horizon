using ContractCore.sdk.test.Application;
using Microsoft.Data.SqlClient;
using Toolbox.Tools;

namespace ContractCore.sdk.test.Store;

public class VariantTests
{
    private readonly ITestOutputHelper _outputHelper;
    public VariantTests(ITestOutputHelper outputHelper) => _outputHelper = outputHelper;

    [Fact]
    public async Task CreateAndGet()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct(basePriceCents: 2500);
        var record = new VariantRecord
        {
            ProductId = product.ProductId!.Value,
            VariantKey = TestHost.Unique("variant"),
            Sku = TestHost.Unique("sku"),
            Size = "M",
            Color = "Red",
            PriceCents = 2700,
            StockQty = 12,
            Status = VariantStatus.Active,
            JsonData = "{\"fit\":\"slim\"}",
        };

        long variantId = (await host.Store.Variants.Save(record)).BeOk().Value;
        (variantId > 0).BeTrue();

        var expected = record with
        {
            VariantId = variantId,
            ProductKey = product.ProductKey,
            ProductName = product.Name,
            EffectivePriceCents = 2700,
            CurrencyCode = product.CurrencyCode,
        };

        Normalize((await host.Store.Variants.Get(variantId)).BeOk().Value).Be(expected);
        Normalize((await host.Store.Variants.Get(record.VariantKey)).BeOk().Value).Be(expected);
        Normalize((await host.Store.Variants.GetBySku(record.Sku)).BeOk().Value).Be(expected);
    }

    [Fact]
    public async Task EffectivePriceFallsBackToProductBasePrice()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct(basePriceCents: 4100);

        var variant = await host.CreateVariant(product.ProductId!.Value, priceCents: null);
        variant.PriceCents.BeNull();
        variant.EffectivePriceCents.Be(4100);

        var overridden = await host.CreateVariant(product.ProductId!.Value, priceCents: 0);
        overridden.PriceCents.Be(0);
        overridden.EffectivePriceCents.Be(0);
    }

    [Fact]
    public async Task Update()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct(basePriceCents: 1000);
        var otherProduct = await host.CreateProduct(basePriceCents: 1500);
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 5, priceCents: 1200);

        var updated = variant with
        {
            ProductId = otherProduct.ProductId!.Value,
            VariantKey = TestHost.Unique("variant-updated"),
            Sku = TestHost.Unique("sku-updated"),
            Size = TestHost.UniqueSize(),
            Color = "Green",
            PriceCents = null,
            StockQty = 42,
            Status = VariantStatus.Inactive,
            JsonData = "{\"discontinued\":true}",
        };

        (await host.Store.Variants.Save(updated)).BeOk().Value.Be(variant.VariantId!.Value);

        var expected = updated with
        {
            ProductKey = otherProduct.ProductKey,
            ProductName = otherProduct.Name,
            EffectivePriceCents = 1500,
            CurrencyCode = otherProduct.CurrencyCode,
        };

        Normalize((await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value).Be(Normalize(expected));
        (await host.Store.Variants.Get(variant.VariantKey)).BeNotFound();
        (await host.Store.Variants.GetBySku(variant.Sku)).BeNotFound();
    }

    [Fact]
    public async Task UpdateNotFound()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var record = NewVariant(product.ProductId!.Value) with { VariantId = long.MaxValue };

        (await host.Store.Variants.Save(record)).BeNotFound();
        (await host.Store.Variants.Get(record.VariantKey)).BeNotFound();
    }

    [Fact]
    public async Task DuplicateVariantKeyThrows()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Variants.Save(NewVariant(product.ProductId!.Value) with { VariantKey = variant.VariantKey }));
    }

    [Fact]
    public async Task DuplicateSkuThrows()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Variants.Save(NewVariant(product.ProductId!.Value) with { Sku = variant.Sku }));
    }

    [Fact]
    public async Task DuplicateSizeAndColorForProductThrows()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var otherProduct = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Variants.Save(NewVariant(product.ProductId!.Value) with { Size = variant.Size, Color = variant.Color }));

        // Same size/color is allowed on a different product
        (await host.Store.Variants.Save(NewVariant(otherProduct.ProductId!.Value) with { Size = variant.Size, Color = variant.Color })).BeOk();
    }

    [Fact]
    public async Task UnknownProductThrows()
    {
        using var host = new TestHost(_outputHelper);

        await Verify.ThrowsAsync<SqlException>(() => host.Store.Variants.Save(NewVariant(long.MaxValue)));
    }

    [Fact]
    public async Task InvalidRecordThrows()
    {
        using var host = new TestHost(_outputHelper);
        var valid = NewVariant(1);

        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Variants.Save(null!));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Variants.Save(valid with { ProductId = 0 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Variants.Save(valid with { VariantKey = "" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Variants.Save(valid with { Sku = "" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Variants.Save(valid with { Size = "" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Variants.Save(valid with { Color = "" }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Variants.Save(valid with { PriceCents = -1 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Variants.Save(valid with { StockQty = -1 }));
        await Verify.ThrowsAsync<ArgumentException>(() => host.Store.Variants.Save(valid with { Status = (VariantStatus)99 }));
    }

    [Fact]
    public async Task GetNotFound()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Variants.Get(long.MaxValue)).BeNotFound();
        (await host.Store.Variants.Get(TestHost.Unique("variant"))).BeNotFound();
        (await host.Store.Variants.GetBySku(TestHost.Unique("sku"))).BeNotFound();
        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Variants.Get(""));
        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Variants.GetBySku(""));
    }

    [Fact]
    public async Task ListOrderedByColorThenSize()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var otherProduct = await host.CreateProduct();
        long productId = product.ProductId!.Value;

        var redS = await host.CreateVariant(productId, color: "Red", size: "S");
        var blueM = await host.CreateVariant(productId, color: "Blue", size: "M");
        var blueL = await host.CreateVariant(productId, color: "Blue", size: "L");
        await host.CreateVariant(otherProduct.ProductId!.Value);

        long?[] expectedOrder = [blueL.VariantId, blueM.VariantId, redS.VariantId];

        var byId = (await host.Store.Variants.List(productId)).BeOk().Value;
        byId.Select(x => x.VariantId).SequenceEqual(expectedOrder).BeTrue();
        Normalize(byId[0]).Be(Normalize(blueL));

        var byKey = (await host.Store.Variants.List(product.ProductKey)).BeOk().Value;
        byKey.Select(x => x.VariantId).SequenceEqual(expectedOrder).BeTrue();
    }

    [Fact]
    public async Task ListEmpty()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();

        (await host.Store.Variants.List(product.ProductId!.Value)).BeOk().Value.Count.Be(0);
        (await host.Store.Variants.List(long.MaxValue)).BeOk().Value.Count.Be(0);
        (await host.Store.Variants.List(TestHost.Unique("product"))).BeOk().Value.Count.Be(0);
        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Variants.List(""));
    }

    [Fact]
    public async Task AdjustStock()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 10);
        long variantId = variant.VariantId!.Value;

        var increased = (await host.Store.Variants.AdjustStock(variantId, 5)).BeOk().Value;
        increased.VariantId.Be(variantId);
        increased.StockQty.Be(15);
        Normalize(increased).Be(Normalize(variant with { StockQty = 15 }));

        (await host.Store.Variants.AdjustStock(variantId, 0)).BeOk().Value.StockQty.Be(15);
        (await host.Store.Variants.AdjustStock(variantId, -15)).BeOk().Value.StockQty.Be(0);

        (await host.Store.Variants.Get(variantId)).BeOk().Value.StockQty.Be(0);
    }

    [Fact]
    public async Task AdjustStockInsufficientConflict()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value, stockQty: 3);

        (await host.Store.Variants.AdjustStock(variant.VariantId!.Value, -4)).BeConflict();
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk().Value.StockQty.Be(3);
    }

    [Fact]
    public async Task AdjustStockNotFoundConflict()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Variants.AdjustStock(long.MaxValue, 1)).BeConflict();
    }

    [Fact]
    public async Task DeleteById()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);

        (await host.Store.Variants.Delete(variant.VariantId!.Value)).BeOk();
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeNotFound();
        (await host.Store.Products.Get(product.ProductId!.Value)).BeOk();
    }

    [Fact]
    public async Task DeleteByKey()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);

        (await host.Store.Variants.Delete(variant.VariantKey)).BeOk();
        (await host.Store.Variants.Get(variant.VariantKey)).BeNotFound();
    }

    [Fact]
    public async Task DeleteNotFoundIsOk()
    {
        using var host = new TestHost(_outputHelper);

        (await host.Store.Variants.Delete(long.MaxValue)).BeOk();
        (await host.Store.Variants.Delete(TestHost.Unique("variant"))).BeOk();
        await Verify.ThrowsAsync<ArgumentNullException>(() => host.Store.Variants.Delete(""));
    }

    [Fact]
    public async Task DeleteRemovesImageLinksButKeepsImages()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var variantImage = await host.CreateVariantImage(variant.VariantId!.Value);

        (await host.Store.Variants.Delete(variant.VariantId!.Value)).BeOk();

        (await host.Store.VariantImages.Get(variantImage.VariantImageId!.Value)).BeNotFound();
        (await host.Store.Images.Get(variantImage.ImageId)).BeOk();
    }

    [Fact]
    public async Task DeleteOrderedVariantConflict()
    {
        using var host = new TestHost(_outputHelper);
        var product = await host.CreateProduct();
        var variant = await host.CreateVariant(product.ProductId!.Value);
        var order = await host.CreateOrder();
        (await host.Store.Orders.AddItem(order.OrderId!.Value, variant.VariantId!.Value, 1)).BeOk();

        (await host.Store.Variants.Delete(variant.VariantId!.Value)).BeConflict();
        (await host.Store.Variants.Delete(variant.VariantKey)).BeConflict();
        (await host.Store.Variants.Get(variant.VariantId!.Value)).BeOk();
    }

    private static VariantRecord NewVariant(long productId) => new()
    {
        ProductId = productId,
        VariantKey = TestHost.Unique("variant"),
        Sku = TestHost.Unique("sku"),
        Size = TestHost.UniqueSize(),
        Color = "Black",
    };

    private static VariantRecord Normalize(VariantRecord record) => record with { CreatedUtc = default, ModifiedUtc = default };
}
