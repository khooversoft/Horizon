using System.Collections.Frozen;

namespace Toolbox.Data;

public sealed record UpsertOption
{
    public const string DefaultContentType = "application/octet-stream";

    public static UpsertOption Default { get; } = new();

    /// <summary>
    /// Content type of the blob; when null, it is inferred from the path's file extension
    /// (e.g. ".png" -> "image/png"), falling back to <see cref="DefaultContentType"/>.
    /// </summary>
    public string? ContentType { get; init; }
    public TimeSpan MaxAge { get; init; } = TimeSpan.FromHours(1);
    public bool IsPublic { get; init; } = true;
    public bool IsImmutable { get; init; } = false;

    public string GetContentType(string path) => ContentType ?? BlobContentType.FromPath(path);

    public string GetCacheControl()
    {
        long seconds = Math.Max(0, (long)MaxAge.TotalSeconds);
        string scope = IsPublic ? "public" : "private";

        return IsImmutable ? $"{scope}, max-age={seconds}, immutable" : $"{scope}, max-age={seconds}";
    }
}

public static class BlobContentType
{
    private static readonly FrozenDictionary<string, string> _map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [".apng"] = "image/apng",
        [".avif"] = "image/avif",
        [".bmp"] = "image/bmp",
        [".gif"] = "image/gif",
        [".ico"] = "image/x-icon",
        [".jpeg"] = "image/jpeg",
        [".jpg"] = "image/jpeg",
        [".png"] = "image/png",
        [".svg"] = "image/svg+xml",
        [".tif"] = "image/tiff",
        [".tiff"] = "image/tiff",
        [".webp"] = "image/webp",
        [".css"] = "text/css",
        [".htm"] = "text/html",
        [".html"] = "text/html",
        [".js"] = "text/javascript",
        [".json"] = "application/json",
        [".pdf"] = "application/pdf",
        [".txt"] = "text/plain",
        [".xml"] = "application/xml",
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    public static string FromPath(string? path)
    {
        string extension = Path.GetExtension(path ?? string.Empty);
        return _map.TryGetValue(extension, out string? contentType) ? contentType : UpsertOption.DefaultContentType;
    }
}