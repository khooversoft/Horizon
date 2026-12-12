using Toolbox.Extensions;

namespace Toolbox.Tools;

public static class StorePathTool
{
    /// <summary>
    /// Test if path is valid
    /// 
    /// 1) Path must not be null or empty
    /// 2) Path must not start with a slash
    /// 3) Path must not end with a slash
    /// 4) Path must only container valid characters, a-z, A-Z, 0-9, -, _, /, @, and .
    /// </summary>
    /// <param name="path"></param>
    /// <returns></returns>
    public static bool IsPathValid(string path, bool wildCard = false)
    {
        if (string.IsNullOrEmpty(path)) return false;

        ReadOnlySpan<char> span = path.AsSpan();

        if (span[0] == '/' || span[^1] == '/') return false;

        for (int i = 0; i < span.Length; i++)
        {
            char c = span[i];

            bool isValid = c switch
            {
                >= 'a' and <= 'z' => true,
                >= 'A' and <= 'Z' => true,
                >= '0' and <= '9' => true,
                '-' or '_' or '/' or '@' or '.' => true,
                '*' when wildCard => true,
                _ => false,
            };

            if (!isValid) return false;
        }

        return true;
    }

    /// <summary>
    /// If no wildcard is present, appends a recursive wildcard to the path.
    /// If a wildcard pattern is already present, returns the path unchanged.
    /// If the path ends with a redundant recursive file pattern, normalizes it to the recursive folder pattern.
    /// 
    /// "file" => "file/**/*"
    /// "file/**" => "file/**/*"
    /// "file.*" => "file.*"
    /// "file/*" => "file/*"
    /// "file/*/*.json" => "file/*/*.json"
    /// "file/**/*.json" => "file/**/*.json"
    /// "file/**/*.*" => "file/**/*"
    /// "file/**/*.json" => "file/**/*.json"
    /// 
    /// </summary>
    /// <param name="path"></param>
    /// <returns></returns>
    public static string AddRecursiveSafe(string? path)
    {
        if (path.IsEmpty()) return "**";

        return path switch
        {
            "**" => path,
            string value when value.EndsWith("/**/*.*") => value[..^2],
            string value when value.EndsWith("/**") => value + "/*",
            string value when value.Contains('*') => value,
            _ => path + "/**/*",
        };
    }

    /// <summary>
    /// Builds a normalized path from the provided segments and returns the root portion before the first wildcard
    /// segment.
    /// </summary>
    /// <remarks>Input segments are split on `/`, empty segments are removed, and the result is rejoined with
    /// `/` before wildcard evaluation.</remarks>
    /// <param name="path">The primary path segment. Cannot be null or empty.</param>
    /// <param name="additionalPaths">Additional path segments to append to the primary path.</param>
    /// <returns>The combined path when no wildcard is present; otherwise, the path up to the directory immediately preceding the
    /// first `*` wildcard. Returns an empty string when the wildcard appears before any directory separator.</returns>
    public static string GetRootPath(string path, params string[] additionalPaths)
    {
        var fullPath = path.NotEmpty().ToEnumerable()
            .Concat(additionalPaths)
            .SelectMany(x => x.Split('/', StringSplitOptions.RemoveEmptyEntries))
            .Join('/');

        int idx = fullPath.IndexOf('*');

        var rootPath = idx switch
        {
            -1 => fullPath,
            int v => fullPath[..v].Func(x =>
            {
                int lastSlashIdx = x.LastIndexOf('/');

                return lastSlashIdx switch
                {
                    -1 => string.Empty,
                    var v when v == x.Length - 1 => x[..^1],
                    _ => x[..lastSlashIdx],
                };
            })
        };

        return rootPath;
    }

    /// <summary>
    /// Gets the file name from a store path, preserving the file extension.
    /// </summary>
    /// <param name="path">The full store path.</param>
    /// <returns>The last path segment, including its extension when present.</returns>
    public static string GetFileName(string path)
    {
        path.NotEmpty();

        var span = path.AsSpan().TrimEnd('/');

        if (span.IsEmpty) return string.Empty;

        int lastSlash = span.LastIndexOf('/');
        return lastSlash switch
        {
            -1 => span.ToString(),
            _ => span[(lastSlash + 1)..].ToString(),
        };
    }

    public static string ToSafePath(string path, bool wildCard = false, bool preserveCase = false)
    {
        path.NotEmpty();
        path.Contains("//", StringComparison.Ordinal).BeFalse("Path cannot contain consecutive '/' characters.");

        Span<char> safeChars = stackalloc char[path.Length];
        ReadOnlySpan<char> readPath = path.AsSpan();
        int toIndex = 0;
        int fromIndex = readPath is ['/', ..] ? 1 : 0;

        // Convert remaining characters to safe chars
        while (fromIndex < readPath.Length)
        {
            char c = readPath[fromIndex];
            safeChars[toIndex] = c switch
            {
                >= 'a' and <= 'z' => c,
                >= 'A' and <= 'Z' => preserveCase ? c : char.ToLowerInvariant(c),
                >= '0' and <= '9' => c,
                '-' or '_' or '/' or '@' or '.' => c,
                '*' when wildCard => c,
                _ => '_'
            };
            toIndex++;
            fromIndex++;
        }

        if (toIndex > 0 && safeChars[toIndex - 1] == '/') toIndex--;

        return new string(safeChars[..toIndex]);
    }

    /// <summary>
    /// Determines whether a path contains a recursive wildcard '*' or '?'
    /// </summary>
    /// <param name="path"></param>
    /// <returns>true if contains '*' or '?'</returns>
    public static bool IsPathRecursive(string? path)
    {
        if (path is null) return false;

        var span = path.AsSpan();
        return span.ContainsAny('*', '?');
    }
}