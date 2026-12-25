using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Logging;
using Toolbox.Extensions;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.Data;

/// <summary>
/// Stores, retrieves, searches, and deletes blobs in an Azure Blob container.
/// </summary>
public class BlobStore
{
    private readonly BlobContainerClient _blobContainerClient;
    private readonly ILogger<BlobStore> _logger;
    private readonly BlobStoreOption _blobStoreOption;

    public BlobStore(BlobStoreOption blobStoreOption, ILogger<BlobStore> logger)
    {
        _blobStoreOption = blobStoreOption.NotNull().Action(x => x.Validate().ThrowOnError());
        _logger = logger.NotNull();

        BlobServiceClient serviceClient = blobStoreOption.CreateBlobServiceClient();
        _blobContainerClient = serviceClient.GetBlobContainerClient(blobStoreOption.Container);
        _blobContainerClient.Exists().Assert(x => x == true, $"Blob container does not exist, containerName={blobStoreOption.Container}");
    }

    /// <summary>
    /// Upsert a blob and return ETag
    /// "option" will default values
    /// If <paramref name="data"/> has an ETag, the write only succeeds when it matches the current blob (optimistic concurrency).
    /// </summary>
    public async Task<Option<string>> Upsert(string path, DataETag data, UpsertOption? option = null)
    {
        data.NotNull().Assert(x => x.Data.Length > 0, "Data length must be greater than 0");
        option ??= UpsertOption.Default;
        option.Assert(x => x.MaxAge >= TimeSpan.Zero, "MaxAge must not be negative");

        BlobClient blobClient = GetBlobClient(path);
        using var metric = _logger.LogDuration("blobStore-upsert", "path={path}", blobClient.Name);

        var uploadOptions = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders
            {
                ContentType = option.GetContentType(blobClient.Name),
                CacheControl = option.GetCacheControl(),
            },
            Conditions = data.ETag.IsNotEmpty() ? new BlobRequestConditions { IfMatch = new ETag(data.ETag) } : null,
        };

        try
        {
            Response<BlobContentInfo> response = await blobClient.UploadAsync(BinaryData.FromBytes(data.Data.AsMemory()), uploadOptions).ConfigureAwait(false);
            string etag = response.Value.ETag.ToString();

            _logger.LogDebug("Upserted blob path={path}, length={length}, eTag={etag}", blobClient.Name, data.Data.Length, etag);
            return etag;
        }
        catch (RequestFailedException ex) when (ex.Status == 412 || ex.ErrorCode == BlobErrorCode.ConditionNotMet)
        {
            _logger.LogWarning(ex, "ETag condition not met, path={path}", blobClient.Name);
            return (StatusCode.Conflict, $"ETag is not valid (ConditionNotMet), path={blobClient.Name}");
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            _logger.LogWarning(ex, "Blob not found for conditional upsert, path={path}", blobClient.Name);
            return (StatusCode.NotFound, $"Blob not found, path={blobClient.Name}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upsert blob path={path}", blobClient.Name);
            return (StatusCode.InternalServerError, ex.Message.ToSafeLoggingFormat());
        }
    }

    /// <summary>
    /// Delete exact path, no wild cards / matter support
    /// </summary>
    public async Task<Option> Delete(string path)
    {
        BlobClient blobClient = GetBlobClient(path);
        using var metric = _logger.LogDuration("blobStore-delete", "path={path}", blobClient.Name);

        try
        {
            Response<bool> response = await blobClient.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots).ConfigureAwait(false);
            if (!response.Value)
            {
                _logger.LogDebug("Blob does not exist, path={path}", blobClient.Name);
                return StatusCode.NotFound;
            }

            _logger.LogDebug("Deleted blob path={path}", blobClient.Name);
            return StatusCode.OK;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete blob path={path}", blobClient.Name);
            return (StatusCode.InternalServerError, ex.Message.ToSafeLoggingFormat());
        }
    }

    /// <summary>
    /// Verify the path exist
    /// </summary>
    public async Task<bool> Exists(string path)
    {
        BlobClient blobClient = GetBlobClient(path);

        try
        {
            Response<bool> response = await blobClient.ExistsAsync().ConfigureAwait(false);
            return response.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check if blob exists, path={path}", blobClient.Name);
            return false;
        }
    }

    /// <summary>
    /// Get the blob data from the path
    /// </summary>
    public async Task<Option<DataETag>> Get(string path)
    {
        BlobClient blobClient = GetBlobClient(path);
        using var metric = _logger.LogDuration("blobStore-get", "path={path}", blobClient.Name);

        try
        {
            Response<BlobDownloadResult> response = await blobClient.DownloadContentAsync().ConfigureAwait(false);

            byte[] data = response.Value.Content.ToArray();
            string etag = response.Value.Details.ETag.ToString();

            _logger.LogDebug("Read blob path={path}, size={size}, eTag={etag}", blobClient.Name, data.Length, etag);
            return new DataETag(data, etag);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            _logger.LogDebug("Blob not found, path={path}", blobClient.Name);
            return (StatusCode.NotFound, $"Blob not found, path={blobClient.Name}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read blob path={path}", blobClient.Name);
            return (StatusCode.InternalServerError, ex.Message.ToSafeLoggingFormat());
        }
    }

    /// <summary>
    /// Get the internet version of the URL for the path
    /// Verify that path exist before returning the path
    /// </summary>
    public async Task<Option<string>> GetImageUrl(string path)
    {
        BlobClient blobClient = GetBlobClient(path);

        if (!await Exists(path).ConfigureAwait(false))
        {
            _logger.LogDebug("Blob does not exist, cannot return URL, path={path}", blobClient.Name);
            return (StatusCode.NotFound, $"Blob not found, path={blobClient.Name}");
        }

        return blobClient.Uri.AbsoluteUri;
    }

    /// <summary>
    /// Return blob info for the path
    /// </summary>
    public async Task<Option<BlobInfo>> GetInfo(string path)
    {
        BlobClient blobClient = GetBlobClient(path);
        using var metric = _logger.LogDuration("blobStore-getInfo", "path={path}", blobClient.Name);

        try
        {
            Response<BlobProperties> response = await blobClient.GetPropertiesAsync().ConfigureAwait(false);
            BlobProperties properties = response.Value;

            return new BlobInfo
            {
                Path = _blobStoreOption.RemoveBaseRoot(blobClient.Name),
                ETag = properties.ETag.ToString(),
                ContentType = properties.ContentType,
                CacheControl = properties.CacheControl,
                ContentLength = properties.ContentLength,
                LastModified = properties.LastModified,
            };
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            _logger.LogDebug("Blob not found, path={path}", blobClient.Name);
            return (StatusCode.NotFound, $"Blob not found, path={blobClient.Name}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get blob properties, path={path}", blobClient.Name);
            return (StatusCode.InternalServerError, ex.Message.ToSafeLoggingFormat());
        }
    }

    /// <summary>
    /// Use "PathMatching"
    /// Returned paths are relative to the store's BasePath.
    /// </summary>
    public async Task<IReadOnlyList<BlobInfo>> Search(string path)
    {
        string pattern = _blobStoreOption.WithBasePath(path.NotEmpty());
        var matcher = new PathMatching(pattern);
        string? prefix = matcher.BasePath.IsEmpty() ? null : matcher.BasePath;

        using var metric = _logger.LogDuration("blobStore-search", "pattern={pattern}", pattern);
        var list = new List<BlobInfo>();

        try
        {
            var listOptions = new GetBlobsOptions { Traits = BlobTraits.Metadata, Prefix = prefix };
            await foreach (BlobItem item in _blobContainerClient.GetBlobsAsync(listOptions).ConfigureAwait(false))
            {
                // Hierarchical namespace accounts surface directories as zero-length marker blobs
                if (item.Metadata?.ContainsKey("hdi_isfolder") == true) continue;
                if (!matcher.IsMatch(item.Name)) continue;

                list.Add(new BlobInfo
                {
                    Path = _blobStoreOption.RemoveBaseRoot(item.Name),
                    ETag = ToQuotedETag(item.Properties.ETag),
                    ContentType = item.Properties.ContentType ?? string.Empty,
                    CacheControl = item.Properties.CacheControl,
                    ContentLength = item.Properties.ContentLength ?? 0,
                    LastModified = item.Properties.LastModified ?? DateTimeOffset.MinValue,
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to search blobs, pattern={pattern}", pattern);
            return Array.Empty<BlobInfo>();
        }

        _logger.LogDebug("Search pattern={pattern}, count={count}", pattern, list.Count);
        return list.AsReadOnly();
    }

    /// <summary>
    /// Delete all paths that match, can be used to clear all blobs "**/*"
    /// A path without wildcards deletes the exact blob and everything under it as a folder (e.g. "images" -> "images/**/*").
    /// Returns NotFound when nothing matched.
    /// </summary>
    public async Task<Option> SearchDelete(string path)
    {
        path.NotEmpty();
        using var metric = _logger.LogDuration("blobStore-searchDelete", "path={path}", path);

        IEnumerable<BlobInfo> matches = await Search(path).ConfigureAwait(false);
        if (path.IndexOfAny(_globChars) < 0)
        {
            matches = matches.Concat(await Search(StorePathTool.AddRecursiveSafe(path)).ConfigureAwait(false));
        }

        string[] paths = matches.Select(x => x.Path).Distinct(StringComparer.Ordinal).ToArray();
        if (paths.Length == 0) return StatusCode.NotFound;

        Option result = StatusCode.OK;
        foreach (string item in paths)
        {
            Option deleteOption = await Delete(item).ConfigureAwait(false);
            if (deleteOption.IsOk() || deleteOption.IsNotFound()) continue;

            _logger.LogError("Failed to delete blob path={path}, error={error}", item, deleteOption.ToString());
            if (result.IsOk()) result = deleteOption;
        }

        _logger.LogDebug("SearchDelete path={path}, count={count}", path, paths.Length);
        return result;
    }

    private static readonly char[] _globChars = ['*', '?', '[', '{'];

    private BlobClient GetBlobClient(string path) => _blobContainerClient.GetBlobClient(_blobStoreOption.WithBasePath(path.NotEmpty()));

    // Blob listings return unquoted ETags while upload/properties headers are quoted; normalize to the header form.
    private static string ToQuotedETag(ETag? etag)
    {
        string value = etag?.ToString() ?? string.Empty;
        if (value.Length == 0 || value.StartsWith('"') || value.StartsWith("W/", StringComparison.Ordinal)) return value;

        return $"\"{value}\"";
    }
}
