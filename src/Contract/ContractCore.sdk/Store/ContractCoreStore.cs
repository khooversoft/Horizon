using ContractCore.sdk.Application;
using Microsoft.Extensions.DependencyInjection;
using Toolbox.Data;
using Toolbox.Tools;

namespace ContractCore.sdk;

public class ContractCoreStore
{
    public ContractCoreStore(ISqlClient<ContractCoreStore> client, IServiceProvider serviceProvider)
    {
        client.NotNull();
        serviceProvider.NotNull();

        Customers = ActivatorUtilities.CreateInstance<CustomerEntity>(serviceProvider, client);
        CustomerFavorites = ActivatorUtilities.CreateInstance<CustomerFavoriteEntity>(serviceProvider, client);
        Products = ActivatorUtilities.CreateInstance<ProductEntity>(serviceProvider, client);
        Images = ActivatorUtilities.CreateInstance<ImageEntity>(serviceProvider, client);
        Variants = ActivatorUtilities.CreateInstance<VariantEntity>(serviceProvider, client);
        ProductImages = ActivatorUtilities.CreateInstance<ProductImageEntity>(serviceProvider, client);
        VariantImages = ActivatorUtilities.CreateInstance<VariantImageEntity>(serviceProvider, client);
        Orders = ActivatorUtilities.CreateInstance<OrderEntity>(serviceProvider, client);
        Payments = ActivatorUtilities.CreateInstance<PaymentEntity>(serviceProvider, client);
        Shipments = ActivatorUtilities.CreateInstance<ShipmentEntity>(serviceProvider, client);
    }

    public CustomerEntity Customers { get; }
    public CustomerFavoriteEntity CustomerFavorites { get; }
    public ProductEntity Products { get; }
    public ImageEntity Images { get; }
    public ProductImageEntity ProductImages { get; }
    public VariantEntity Variants { get; }
    public VariantImageEntity VariantImages { get; }
    public OrderEntity Orders { get; }
    public PaymentEntity Payments { get; }
    public ShipmentEntity Shipments { get; }
}
