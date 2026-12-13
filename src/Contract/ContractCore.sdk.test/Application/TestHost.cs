using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk.test.Application;

/// <summary>
/// Builds a service provider against the local SQL Server database published by
/// ContractCore.db (see ContractCore.db.publish.xml, database "ContractCore" on localhost).
/// </summary>
public sealed class TestHost : IDisposable
{
    public const string ConnectionString = "Data Source=localhost;Initial Catalog=ContractCore;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;Connect Timeout=60";

    private readonly ServiceProvider _serviceProvider;

    public TestHost(ITestOutputHelper outputHelper, Action<IServiceCollection>? configure = null)
    {
        outputHelper.NotNull();

        var services = new ServiceCollection();
        services.AddLogging(c => c.AddLambda(outputHelper.WriteLine).AddFilter(_ => true));
        services.AddContractCore(new ContractCoreOption { ConnectionString = ConnectionString });
        configure?.Invoke(services);

        _serviceProvider = services.BuildServiceProvider();
        Store = _serviceProvider.GetRequiredService<ContractCoreStore>();
    }

    public ContractCoreStore Store { get; }

    public void Dispose() => _serviceProvider.Dispose();

    public static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    public static string UniqueEmail() => $"test-{Guid.NewGuid():N}@example.com";

    public static string UniqueDatalakePath(string folder) => $"catalog/{folder}/{Guid.NewGuid():N}.jpg";

    public static string UniqueSize() => Guid.NewGuid().ToString("N")[..8];

    /// <summary>
    /// Reads every page of a paged list; the database is shared, so a single page may not contain the test's rows
    /// </summary>
    public static async Task<IReadOnlyList<T>> ReadAll<T>(Func<int, int, Task<Option<IReadOnlyList<T>>>> list, int pageSize = 500)
    {
        var result = new List<T>();

        for (int offset = 0; ; offset += pageSize)
        {
            var page = (await list(offset, pageSize)).BeOk().Value;
            result.AddRange(page);
            if (page.Count < pageSize) return result;
        }
    }

    // Saves return only the ID, these helpers save then read the record back

    public async Task<ProductRecord> SaveProduct(ProductRecord record)
    {
        long id = (await Store.Products.Save(record)).BeOk().Value;
        return (await Store.Products.Get(id)).BeOk().Value;
    }

    public async Task<ImageRecord> SaveImage(ImageRecord record)
    {
        long id = (await Store.Images.Save(record)).BeOk().Value;
        return (await Store.Images.Get(id)).BeOk().Value;
    }

    public async Task<VariantRecord> SaveVariant(VariantRecord record)
    {
        long id = (await Store.Variants.Save(record)).BeOk().Value;
        return (await Store.Variants.Get(id)).BeOk().Value;
    }

    public async Task<ProductImageRecord> SaveProductImage(ProductImageRecord record)
    {
        long id = (await Store.ProductImages.Save(record)).BeOk().Value;
        return (await Store.ProductImages.Get(id)).BeOk().Value;
    }

    public async Task<VariantImageRecord> SaveVariantImage(VariantImageRecord record)
    {
        long id = (await Store.VariantImages.Save(record)).BeOk().Value;
        return (await Store.VariantImages.Get(id)).BeOk().Value;
    }

    public async Task<CustomerRecord> SaveCustomer(CustomerRecord record)
    {
        long id = (await Store.Customers.Save(record)).BeOk().Value;
        return (await Store.Customers.Get(id)).BeOk().Value;
    }

    public async Task<CustomerFavoriteRecord> SaveCustomerFavorite(long customerId, string productKey)
    {
        (await Store.CustomerFavorites.Save(new CustomerFavoriteRecord { CustomerId = customerId, ProductKey = productKey })).BeOk();
        return (await Store.CustomerFavorites.Get(customerId, productKey)).BeOk().Value;
    }

    public async Task<OrderRecord> SaveOrder(OrderRecord record)
    {
        long id = (await Store.Orders.Save(record)).BeOk().Value;
        return (await Store.Orders.Get(id)).BeOk().Value;
    }

    public async Task<PaymentRecord> SavePayment(PaymentRecord record)
    {
        long id = (await Store.Payments.Save(record)).BeOk().Value;
        return (await Store.Payments.Get(id)).BeOk().Value;
    }

    public async Task<ShipmentRecord> SaveShipment(ShipmentRecord record)
    {
        long id = (await Store.Shipments.Save(record)).BeOk().Value;
        return (await Store.Shipments.Get(id)).BeOk().Value;
    }

    public Task<ProductRecord> CreateProduct(int basePriceCents = 2500, ProductStatus status = ProductStatus.Active, string name = "Test Product") => SaveProduct(new ProductRecord
    {
        ProductKey = Unique("product"),
        Name = name,
        Description = "Test product description",
        BasePriceCents = basePriceCents,
        Status = status,
    });

    public Task<VariantRecord> CreateVariant(long productId, int stockQty = 10, int? priceCents = null, VariantStatus status = VariantStatus.Active, string color = "Black", string? size = null) => SaveVariant(new VariantRecord
    {
        ProductId = productId,
        VariantKey = Unique("variant"),
        Sku = Unique("sku"),
        Size = size ?? UniqueSize(),
        Color = color,
        PriceCents = priceCents,
        StockQty = stockQty,
        Status = status,
    });

    public Task<ImageRecord> CreateImage(string folder = "test") => SaveImage(new ImageRecord
    {
        ImageKey = Unique("image"),
        DatalakePath = UniqueDatalakePath(folder),
        ContentType = "image/jpeg",
        AltText = "Test image",
    });

    public async Task<ProductImageRecord> CreateProductImage(long productId, long? imageId = null)
    {
        imageId ??= (await CreateImage($"product/{productId}")).ImageId!.Value;
        return await SaveProductImage(new ProductImageRecord { ProductId = productId, ImageId = imageId.Value });
    }

    public async Task<VariantImageRecord> CreateVariantImage(long variantId, long? imageId = null)
    {
        imageId ??= (await CreateImage($"variant/{variantId}")).ImageId!.Value;
        return await SaveVariantImage(new VariantImageRecord { VariantId = variantId, ImageId = imageId.Value });
    }

    public Task<CustomerRecord> CreateCustomer() => SaveCustomer(new CustomerRecord
    {
        Email = UniqueEmail(),
        FirstName = "Test",
        LastName = "Customer",
        Phone = "555-0100",
    });

    public Task<OrderRecord> CreateOrder(long? customerId = null, string? email = null) => SaveOrder(new OrderRecord
    {
        CustomerId = customerId,
        Email = email ?? UniqueEmail(),
        ShippingCents = 500,
        TaxCents = 200,
        DiscountCents = 100,
        ShipName = "Test Customer",
        ShipLine1 = "1 Main St",
        ShipCity = "Seattle",
        ShipRegion = "WA",
        ShipPostalCode = "98101",
        ShipCountryCode = "US",
    });
}
