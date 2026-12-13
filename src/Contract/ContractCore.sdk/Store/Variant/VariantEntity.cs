using System.Data;
using ContractCore.sdk.Application;
using Microsoft.Extensions.Logging;
using Toolbox.Data;
using Toolbox.Security;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public class VariantEntity
{
    private readonly ISqlClient _client;
    private readonly ILogger<VariantEntity> _logger;
    private readonly IAuthAccess? _authAccess;
    private readonly IStoreNotify? _storeNotify;

    public VariantEntity(ISqlClient client, ILogger<VariantEntity> logger, IAuthAccess? authAccess = null, IStoreNotify? storeNotify = null)
    {
        _client = client.NotNull();
        _logger = logger.NotNull();

        _authAccess = authAccess;
        _storeNotify = storeNotify;
    }

    /// <summary>
    /// Create (VariantId is null) or update a variant, returns the VariantId
    /// </summary>
    public async Task<Option<long>> Save(VariantRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await _client.Query()
            .SetCommand("[App].[variant-save]", CommandType.StoredProcedure)
            .AddParameter("@VariantId", record.VariantId)
            .AddParameter("@ProductId", record.ProductId)
            .AddParameter("@VariantKey", record.VariantKey)
            .AddParameter("@Sku", record.Sku)
            .AddParameter("@Size", record.Size)
            .AddParameter("@Color", record.Color)
            .AddParameter("@PriceCents", record.PriceCents)
            .AddParameter("@StockQty", record.StockQty)
            .AddParameter("@Status", record.Status)
            .AddParameter("@JsonData", record.JsonData)
            .ExecuteSingle<IdReturnRecord, long>(x => x.Id);

        _storeNotify?.Notify(result, $"Saved variant {record.Sku}", $"Failed to save variant {record.Sku}");
        return result;
    }

    public async Task<Option<VariantRecord>> AdjustStock(long variantId, int delta)
    {
        var result = await _client.Query()
            .SetCommand("[App].[variant-stock-adjust]", CommandType.StoredProcedure)
            .AddParameter("@VariantId", variantId)
            .AddParameter("@Delta", delta)
            .Execute<VariantRecord>()
            .ToSingleAsync();

        _storeNotify?.Notify(result, $"Adjusted stock for variant {variantId}", $"Failed to adjust stock for variant {variantId}");
        return result;
    }

    public Task<Option<VariantRecord>> Get(long variantId) => Get(variantId, null, null);

    public Task<Option<VariantRecord>> Get(string variantKey) => Get(null, variantKey.NotEmpty(), null);

    public Task<Option<VariantRecord>> GetBySku(string sku) => Get(null, null, sku.NotEmpty());

    private async Task<Option<VariantRecord>> Get(long? variantId, string? variantKey, string? sku)
    {
        return await _client.Query()
            .SetCommand("[App].[variant-get]", CommandType.StoredProcedure)
            .AddParameter("@VariantId", variantId)
            .AddParameter("@VariantKey", variantKey)
            .AddParameter("@Sku", sku)
            .Execute<VariantRecord>()
            .ToSingleAsync();
    }

    public Task<Option<IReadOnlyList<VariantRecord>>> List(long productId) => List(productId, null);

    public Task<Option<IReadOnlyList<VariantRecord>>> List(string productKey) => List(null, productKey.NotEmpty());

    private async Task<Option<IReadOnlyList<VariantRecord>>> List(long? productId, string? productKey)
    {
        return await _client.Query()
            .SetCommand("[App].[variant-list]", CommandType.StoredProcedure)
            .AddParameter("@ProductId", productId)
            .AddParameter("@ProductKey", productKey)
            .Execute<VariantRecord>();
    }

    /// <summary>
    /// Delete a variant with its image links; fails with Conflict if the variant has been ordered
    /// </summary>
    public Task<Option> Delete(long variantId) => Delete(variantId, null);

    public Task<Option> Delete(string variantKey) => Delete(null, variantKey.NotEmpty());

    private async Task<Option> Delete(long? variantId, string? variantKey)
    {
        var result = await _client.Query()
            .SetCommand("[App].[variant-delete]", CommandType.StoredProcedure)
            .AddParameter("@VariantId", variantId)
            .AddParameter("@VariantKey", variantKey)
            .ExecuteNonQuery();

        _storeNotify?.Notify(result, $"Deleted variant {variantId?.ToString() ?? variantKey}", $"Failed to delete variant {variantId?.ToString() ?? variantKey}");
        return result.ToOptionStatus();
    }
}
