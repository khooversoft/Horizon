using System.Data;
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
    private readonly IFileStore _fileStore;
    private readonly IAuthAccess? _authAccess;
    private readonly IStoreNotify? _storeNotify;

    public ProductImageEntity(ISqlClient client, IFileStore fileStore, ILogger<ProductImageEntity> logger, IAuthAccess? authAccess = null, IStoreNotify? storeNotify = null)
    {
        _client = client.NotNull();
        _fileStore = fileStore.NotNull();
        _logger = logger.NotNull();

        _authAccess = authAccess;
        _storeNotify = storeNotify;
    }

    public async Task<Option<ProductImageRecord>> Save(ProductImageRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await SqlStoreTool.Run(async () =>
        {
            var list = await _client.Query()
                .SetCommand("[App].[product-image-save]", CommandType.StoredProcedure)
                .AddParameter("@ProductImageId", record.ProductImageId)
                .AddParameter("@ProductId", record.ProductId)
                .AddParameter("@DatalakePath", record.DatalakePath)
                .AddParameter("@ContentType", record.ContentType)
                .AddParameter("@AltText", record.AltText)
                .AddParameter("@SortOrder", record.SortOrder)
                .AddParameter("@JsonData", record.JsonData)
                .Execute<ProductImageRecord>();

            return list.ToSingle();
        });

        _storeNotify?.Notify(result, $"Saved image for product {record.ProductId}", $"Failed to save image for product {record.ProductId}");
        return result;
    }

    public Task<Option<ProductImageRecord>> Get(long productImageId) => SqlStoreTool.Run(async () =>
    {
        var list = await _client.Query()
            .SetCommand("[App].[product-image-get]", CommandType.StoredProcedure)
            .AddParameter("@ProductImageId", productImageId)
            .Execute<ProductImageRecord>();

        return list.ToSingle();
    });

    public Task<Option<IReadOnlyList<ProductImageRecord>>> List(long productId) => SqlStoreTool.Run(async () =>
    {
        var list = await _client.Query()
            .SetCommand("[App].[product-image-list]", CommandType.StoredProcedure)
            .AddParameter("@ProductId", productId)
            .Execute<ProductImageRecord>();

        return list.ToListOption();
    });

    /// <summary>
    /// Deletes the image reference and returns the deleted record so the caller can remove the blob from the data lake.
    /// </summary>
    public async Task<Option<ProductImageRecord>> Delete(long productImageId)
    {
        var result = await SqlStoreTool.Run(async () =>
        {
            var list = await _client.Query()
                .SetCommand("[App].[product-image-delete]", CommandType.StoredProcedure)
                .AddParameter("@ProductImageId", productImageId)
                .Execute<ProductImageRecord>();

            return list.ToSingle();
        });

        _storeNotify?.Notify(result, $"Deleted product image {productImageId}", $"Failed to delete product image {productImageId}");
        return result;
    }
}
