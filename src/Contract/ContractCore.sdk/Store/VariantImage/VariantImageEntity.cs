using System.Data;
using ContractCore.sdk.Application;
using Microsoft.Extensions.Logging;
using Toolbox.Data;
using Toolbox.Security;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public class VariantImageEntity
{
    private readonly ISqlClient _client;
    private readonly ILogger<VariantImageEntity> _logger;
    private readonly IAuthAccess? _authAccess;
    private readonly IStoreNotify? _storeNotify;

    public VariantImageEntity(ISqlClient client, ILogger<VariantImageEntity> logger, IAuthAccess? authAccess = null, IStoreNotify? storeNotify = null)
    {
        _client = client.NotNull();
        _logger = logger.NotNull();

        _authAccess = authAccess;
        _storeNotify = storeNotify;
    }

    /// <summary>
    /// Link (VariantImageId is null) or relink an image to a variant, returns the VariantImageId
    /// </summary>
    public async Task<Option<long>> Save(VariantImageRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await _client.Query()
            .SetCommand("[App].[variant-image-save]", CommandType.StoredProcedure)
            .AddParameter("@VariantImageId", record.VariantImageId)
            .AddParameter("@VariantId", record.VariantId)
            .AddParameter("@ImageId", record.ImageId)
            .ExecuteSingle<IdReturnRecord, long>(x => x.Id);

        _storeNotify?.Notify(result, $"Saved image for variant {record.VariantId}", $"Failed to save image for variant {record.VariantId}");
        return result;
    }

    public async Task<Option<VariantImageRecord>> Get(long variantImageId)
    {
        return await _client.Query()
            .SetCommand("[App].[variant-image-get]", CommandType.StoredProcedure)
            .AddParameter("@VariantImageId", variantImageId)
            .Execute<VariantImageRecord>()
            .ToSingleAsync();
    }

    public Task<Option<IReadOnlyList<VariantImageRecord>>> List(long variantId) => List(variantId, null);

    public Task<Option<IReadOnlyList<VariantImageRecord>>> List(string variantKey) => List(null, variantKey.NotEmpty());

    private async Task<Option<IReadOnlyList<VariantImageRecord>>> List(long? variantId, string? variantKey)
    {
        return await _client.Query()
            .SetCommand("[App].[variant-image-list]", CommandType.StoredProcedure)
            .AddParameter("@VariantId", variantId)
            .AddParameter("@VariantKey", variantKey)
            .Execute<VariantImageRecord>();
    }

    /// <summary>
    /// Removes only the variant/image link; the shared image is managed through <see cref="ImageEntity"/>
    /// </summary>
    public async Task<Option> Delete(long variantImageId)
    {
        var result = await _client.Query()
            .SetCommand("[App].[variant-image-delete]", CommandType.StoredProcedure)
            .AddParameter("@VariantImageId", variantImageId)
            .ExecuteNonQuery();

        _storeNotify?.Notify(result, $"Deleted variant image {variantImageId}", $"Failed to delete variant image {variantImageId}");
        return result.ToOptionStatus();
    }
}
