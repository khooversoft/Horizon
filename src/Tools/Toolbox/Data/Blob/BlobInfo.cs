namespace Toolbox.Data;

public sealed record BlobInfo
{
    /// <summary>Path relative to the store's BasePath.</summary>
    public string Path { get; init; } = null!;
    public string ETag { get; init; } = null!;
    public string ContentType { get; init; } = null!;
    public string? CacheControl { get; init; }
    public long ContentLength { get; init; }
    public DateTimeOffset LastModified { get; init; }
}
