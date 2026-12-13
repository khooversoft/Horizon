using System.Data;
using ContractCore.sdk.Application;
using Microsoft.Extensions.Logging;
using Toolbox.Data;
using Toolbox.Security;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public class ProductEntity
{
    private readonly ISqlClient _client;
    private readonly ILogger<ProductEntity> _logger;
    private readonly IAuthAccess? _authAccess;
    private readonly IStoreNotify? _storeNotify;

    public ProductEntity(ISqlClient client, ILogger<ProductEntity> logger, IAuthAccess? authAccess = null, IStoreNotify? storeNotify = null)
    {
        _client = client.NotNull();
        _logger = logger.NotNull();

        _authAccess = authAccess;
        _storeNotify = storeNotify;
    }

    /// <summary>
    /// Create (ProductId is null) or update a product, returns the ProductId
    /// </summary>
    public async Task<Option<long>> Save(ProductRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await _client.Query()
            .SetCommand("[App].[product-save]", CommandType.StoredProcedure)
            .AddParameter("@ProductId", record.ProductId)
            .AddParameter("@ProductKey", record.ProductKey)
            .AddParameter("@Name", record.Name)
            .AddParameter("@Description", record.Description)
            .AddParameter("@BasePriceCents", record.BasePriceCents)
            .AddParameter("@CurrencyCode", record.CurrencyCode)
            .AddParameter("@Status", record.Status)
            .AddParameter("@JsonData", record.JsonData)
            .ExecuteSingle<IdReturnRecord, long>(x => x.Id);

        _storeNotify?.Notify(result, $"Saved product {record.ProductKey}", $"Failed to save product {record.ProductKey}");
        return result;
    }

    public Task<Option<ProductRecord>> Get(long productId) => Get(productId, null);

    public Task<Option<ProductRecord>> Get(string productKey) => Get(null, productKey.NotEmpty());

    private async Task<Option<ProductRecord>> Get(long? productId, string? productKey)
    {
        return await _client.Query()
            .SetCommand("[App].[product-get]", CommandType.StoredProcedure)
            .AddParameter("@ProductId", productId)
            .AddParameter("@ProductKey", productKey)
            .Execute<ProductRecord>()
            .ToSingleAsync();
    }

    public async Task<Option<IReadOnlyList<ProductRecord>>> List(ProductStatus? status = null, int offset = 0, int pageSize = 100)
    {
        return await _client.Query()
            .SetCommand("[App].[product-list]", CommandType.StoredProcedure)
            .AddParameter("@Status", status)
            .AddParameter("@Offset", offset)
            .AddParameter("@PageSize", pageSize)
            .Execute<ProductRecord>();
    }

    /// <summary>
    /// Delete a product with its variants and image links; fails with Conflict if any variant has been ordered
    /// </summary>
    public Task<Option> Delete(long productId) => Delete(productId, null);

    public Task<Option> Delete(string productKey) => Delete(null, productKey.NotEmpty());

    private async Task<Option> Delete(long? productId, string? productKey)
    {
        var result = await _client.Query()
            .SetCommand("[App].[product-delete]", CommandType.StoredProcedure)
            .AddParameter("@ProductId", productId)
            .AddParameter("@ProductKey", productKey)
            .ExecuteNonQuery();

        _storeNotify?.Notify(result, $"Deleted product {productId?.ToString() ?? productKey}", $"Failed to delete product {productId?.ToString() ?? productKey}");
        return result.ToOptionStatus();
    }
}
