using System.Data;
using ContractCore.sdk.Application;
using Microsoft.Extensions.Logging;
using Toolbox.Data;
using Toolbox.Security;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public class ProductImageEntity
{
    private readonly ISqlClient _client;
    private readonly ILogger<ProductImageEntity> _logger;
    private readonly IAuthAccess? _authAccess;
    private readonly IStoreNotify? _storeNotify;

    public ProductImageEntity(ISqlClient client, ILogger<ProductImageEntity> logger, IAuthAccess? authAccess = null, IStoreNotify? storeNotify = null)
    {
        _client = client.NotNull();
        _logger = logger.NotNull();

        _authAccess = authAccess;
        _storeNotify = storeNotify;
    }

    /// <summary>
    /// Link (ProductImageId is null) or relink an image to a product, returns the ProductImageId
    /// </summary>
    public async Task<Option<long>> Save(ProductImageRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await _client.Query()
            .SetCommand("[App].[product-image-save]", CommandType.StoredProcedure)
            .AddParameter("@ProductImageId", record.ProductImageId)
            .AddParameter("@ProductId", record.ProductId)
            .AddParameter("@ImageId", record.ImageId)
            .ExecuteSingle<IdReturnRecord, long>(x => x.Id);

        _storeNotify?.Notify(result, $"Saved image for product {record.ProductId}", $"Failed to save image for product {record.ProductId}");
        return result;
    }

    public async Task<Option<ProductImageRecord>> Get(long productImageId)
    {
        return await _client.Query()
            .SetCommand("[App].[product-image-get]", CommandType.StoredProcedure)
            .AddParameter("@ProductImageId", productImageId)
            .Execute<ProductImageRecord>()
            .ToSingleAsync();
    }

    public Task<Option<IReadOnlyList<ProductImageRecord>>> List(long productId) => List(productId, null);

    public Task<Option<IReadOnlyList<ProductImageRecord>>> List(string productKey) => List(null, productKey.NotEmpty());

    private async Task<Option<IReadOnlyList<ProductImageRecord>>> List(long? productId, string? productKey)
    {
        return await _client.Query()
            .SetCommand("[App].[product-image-list]", CommandType.StoredProcedure)
            .AddParameter("@ProductId", productId)
            .AddParameter("@ProductKey", productKey)
            .Execute<ProductImageRecord>();
    }

    /// <summary>
    /// Removes only the product/image link; the shared image is managed through <see cref="ImageEntity"/>
    /// </summary>
    public async Task<Option> Delete(long productImageId)
    {
        var result = await _client.Query()
            .SetCommand("[App].[product-image-delete]", CommandType.StoredProcedure)
            .AddParameter("@ProductImageId", productImageId)
            .ExecuteNonQuery();

        _storeNotify?.Notify(result, $"Deleted product image {productImageId}", $"Failed to delete product image {productImageId}");
        return result.ToOptionStatus();
    }
}
