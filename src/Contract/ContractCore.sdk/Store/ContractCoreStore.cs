using ContractCore.sdk.Application;
using Microsoft.Extensions.DependencyInjection;
using Toolbox.Data;
using Toolbox.Tools;

namespace ContractCore.sdk;

public class ContractCoreStore
{
    public ContractCoreStore(
        ISqlClient<ContractCoreStore> client,
        [FromKeyedServices(CoreOption.ImageFileStoreName)] IFileStore fileStore,
        IServiceProvider serviceProvider)
    {
        client.NotNull();
        fileStore.NotNull();
        serviceProvider.NotNull();

        Products = ActivatorUtilities.CreateInstance<ProductEntity>(serviceProvider, client);
        Variants = ActivatorUtilities.CreateInstance<VariantEntity>(serviceProvider, client);
        ProductImages = ActivatorUtilities.CreateInstance<ProductImageEntity>(serviceProvider, client, fileStore);
        VariantImages = ActivatorUtilities.CreateInstance<VariantImageEntity>(serviceProvider, client, fileStore);
        Customers = ActivatorUtilities.CreateInstance<CustomerEntity>(serviceProvider, client);
        Orders = ActivatorUtilities.CreateInstance<OrderEntity>(serviceProvider, client);
        Payments = ActivatorUtilities.CreateInstance<PaymentEntity>(serviceProvider, client);
        Shipments = ActivatorUtilities.CreateInstance<ShipmentEntity>(serviceProvider, client);
    }

    public ProductEntity Products { get; }
    public ProductImageEntity ProductImages { get; }
    public VariantEntity Variants { get; }
    public VariantImageEntity VariantImages { get; }
    public CustomerEntity Customers { get; }
    public OrderEntity Orders { get; }
    public PaymentEntity Payments { get; }
    public ShipmentEntity Shipments { get; }
}
