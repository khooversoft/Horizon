using System.Data;
using ContractCore.sdk.Application;
using Microsoft.Extensions.Logging;
using Toolbox.Data;
using Toolbox.Security;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public class ImageEntity
{
    private readonly ISqlClient _client;
    private readonly ILogger<ImageEntity> _logger;
    private readonly IAuthAccess? _authAccess;
    private readonly IStoreNotify? _storeNotify;

    public ImageEntity(ISqlClient client, ILogger<ImageEntity> logger, IAuthAccess? authAccess = null, IStoreNotify? storeNotify = null)
    {
        _client = client.NotNull();
        _logger = logger.NotNull();

        _authAccess = authAccess;
        _storeNotify = storeNotify;
    }

    /// <summary>
    /// Create (ImageId is null) or update an image, returns the ImageId
    /// </summary>
    public async Task<Option<long>> Save(ImageRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await _client.Query()
            .SetCommand("[App].[image-save]", CommandType.StoredProcedure)
            .AddParameter("@ImageId", record.ImageId)
            .AddParameter("@ImageKey", record.ImageKey)
            .AddParameter("@DatalakePath", record.DatalakePath)
            .AddParameter("@ContentType", record.ContentType)
            .AddParameter("@AltText", record.AltText)
            .AddParameter("@JsonData", record.JsonData)
            .ExecuteSingle<IdReturnRecord, long>(x => x.Id);

        _storeNotify?.Notify(result, $"Saved image {record.ImageKey}", $"Failed to save image {record.ImageKey}");
        return result;
    }

    public Task<Option<ImageRecord>> Get(long imageId) => Get(imageId, null);

    public Task<Option<ImageRecord>> Get(string imageKey) => Get(null, imageKey.NotEmpty());

    private async Task<Option<ImageRecord>> Get(long? imageId, string? imageKey)
    {
        return await _client.Query()
            .SetCommand("[App].[image-get]", CommandType.StoredProcedure)
            .AddParameter("@ImageId", imageId)
            .AddParameter("@ImageKey", imageKey)
            .Execute<ImageRecord>()
            .ToSingleAsync();
    }

    public async Task<Option<IReadOnlyList<ImageRecord>>> List(int offset = 0, int pageSize = 100)
    {
        return await _client.Query()
            .SetCommand("[App].[image-list]", CommandType.StoredProcedure)
            .AddParameter("@Offset", offset)
            .AddParameter("@PageSize", pageSize)
            .Execute<ImageRecord>();
    }

    /// <summary>
    /// Delete an image and every product/variant link to it; the caller owns removing the blob from the data lake
    /// </summary>
    public Task<Option> Delete(long imageId) => Delete(imageId, null);

    public Task<Option> Delete(string imageKey) => Delete(null, imageKey.NotEmpty());

    private async Task<Option> Delete(long? imageId, string? imageKey)
    {
        var result = await _client.Query()
            .SetCommand("[App].[image-delete]", CommandType.StoredProcedure)
            .AddParameter("@ImageId", imageId)
            .AddParameter("@ImageKey", imageKey)
            .ExecuteNonQuery();

        _storeNotify?.Notify(result, $"Deleted image {imageId?.ToString() ?? imageKey}", $"Failed to delete image {imageId?.ToString() ?? imageKey}");
        return result.ToOptionStatus();
    }
}
