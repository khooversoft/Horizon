using System.Data;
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
    private readonly IFileStore _fileStore;
    private readonly IAuthAccess? _authAccess;
    private readonly IStoreNotify? _storeNotify;

    public VariantImageEntity(ISqlClient client, IFileStore fileStore, ILogger<VariantImageEntity> logger, IAuthAccess? authAccess = null, IStoreNotify? storeNotify = null)
    {
        _client = client.NotNull();
        _fileStore = fileStore.NotNull();
        _logger = logger.NotNull();

        _authAccess = authAccess;
        _storeNotify = storeNotify;
    }

    public async Task<Option<VariantImageRecord>> Save(VariantImageRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await SqlStoreTool.Run(async () =>
        {
            var list = await _client.Query()
                .SetCommand("[App].[variant-image-save]", CommandType.StoredProcedure)
                .AddParameter("@VariantImageId", record.VariantImageId)
                .AddParameter("@VariantId", record.VariantId)
                .AddParameter("@DatalakePath", record.DatalakePath)
                .AddParameter("@ContentType", record.ContentType)
                .AddParameter("@AltText", record.AltText)
                .AddParameter("@SortOrder", record.SortOrder)
                .AddParameter("@JsonData", record.JsonData)
                .Execute<VariantImageRecord>();

            return list.ToSingle();
        });

        _storeNotify?.Notify(result, $"Saved image for variant {record.VariantId}", $"Failed to save image for variant {record.VariantId}");
        return result;
    }

    public Task<Option<VariantImageRecord>> Get(long variantImageId) => SqlStoreTool.Run(async () =>
    {
        var list = await _client.Query()
            .SetCommand("[App].[variant-image-get]", CommandType.StoredProcedure)
            .AddParameter("@VariantImageId", variantImageId)
            .Execute<VariantImageRecord>();

        return list.ToSingle();
    });

    public Task<Option<IReadOnlyList<VariantImageRecord>>> List(long variantId) => SqlStoreTool.Run(async () =>
    {
        var list = await _client.Query()
            .SetCommand("[App].[variant-image-list]", CommandType.StoredProcedure)
            .AddParameter("@VariantId", variantId)
            .Execute<VariantImageRecord>();

        return list.ToListOption();
    });

    /// <summary>
    /// Deletes the image reference and returns the deleted record so the caller can remove the blob from the data lake.
    /// </summary>
    public async Task<Option<VariantImageRecord>> Delete(long variantImageId)
    {
        var result = await SqlStoreTool.Run(async () =>
        {
            var list = await _client.Query()
                .SetCommand("[App].[variant-image-delete]", CommandType.StoredProcedure)
                .AddParameter("@VariantImageId", variantImageId)
                .Execute<VariantImageRecord>();

            return list.ToSingle();
        });

        _storeNotify?.Notify(result, $"Deleted variant image {variantImageId}", $"Failed to delete variant image {variantImageId}");
        return result;
    }
}
