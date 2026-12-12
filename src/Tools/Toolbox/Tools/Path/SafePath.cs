using System;
using System.Collections.Generic;
using System.Text;
using Toolbox.Extensions;

namespace Toolbox.Tools;

/// <summary>
/// Represents a normalized and safe store path with structured segments for folder, file name, app type, extension, and
/// recursive search behavior.
/// 
/// Resulting paths are normalized to lowercase for consistent identity and matching.
/// 
/// BasePath + Folder + FileName + AppType + Extension
/// 
/// </summary>
/// <remarks>Provides fluent configuration and path-building operations that normalize output to lowercase for
/// consistent path identity and matching.</remarks>
public class SafePath
{
    public string? BasePath { get; set; }
    public string? FolderPath { get; set; }
    public string? FileName { get; set; }
    public string? AppType { get; set; }
    public string? Extension { get; set; }
    public bool IsRecursive { get; set; }

    public SafePath SetPath(string? path)
    {
        if (path.IsEmpty()) return this;

        BasePath = null;
        (FolderPath, FileName, AppType, Extension) = BuildSafePath.Parse(path.NotEmpty());
        IsRecursive = StorePathTool.IsPathRecursive(path);

        return this;
    }

    public SafePath SetFolder(string? folder) => this.Action(x => x.FolderPath = folder);
    public SafePath SetBasePath(string? basePath) => this.Action(x => x.BasePath = basePath);
    public SafePath AppendFolder(string? folder) => this.Action(x => x.FolderPath = (x.FolderPath?.Split('/') ?? []).Append(folder).Join('/'));
    public SafePath SetFileName(string? fileName) => this.Action(x => x.FileName = fileName);
    public SafePath SetAppType(string? appType) => this.Action(x => x.AppType = appType);
    public SafePath SetExtension(string? extension) => this.Action(x => x.Extension = extension);
    public SafePath SetRecursive(bool isRecursive) => this.Action(x => x.IsRecursive = isRecursive);

    /// <summary>
    /// Builds a normalized, safe store path from the folder and file segments, then applies recursive folder-search
    /// formatting when enabled.
    /// </summary>
    /// <remarks>Combines only non-empty path segments before generating the safe path.</remarks>
    /// <returns>The full safe path for the current configuration, including recursive search form when recursion is enabled.</returns>
    public string Build()
    {
        string path = new string?[] { BasePath, FolderPath, FileName }
            .Where(x => x.IsNotEmpty())
            .SelectMany(x => x.NotNull().Split('/', StringSplitOptions.RemoveEmptyEntries))
            .Join('/');

        string fullPath = BuildSafePath.Build(path, AppType, Extension);

        if (IsRecursive) fullPath = StorePathTool.AddRecursiveSafe(fullPath);
        return fullPath.ToLowerInvariant();
    }

    /// <summary>
    /// Builds a search path by combining the folder and search segments and converting it to a recursive-safe pattern.
    /// </summary>
    /// <remarks>Empty path segments are ignored before joining with '/'.</remarks>
    /// <returns>A recursive-safe search path composed from non-empty folder and search path segments.</returns>
    public string BuildSearch()
    {
        string path = new string?[] { BasePath, FolderPath }
            .Where(x => x.IsNotEmpty())
            .SelectMany(x => x?.Split('/', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>())
            .Join('/');

        var newPath = StorePathTool.AddRecursiveSafe(path).ToLowerInvariant();
        return RemoveBasePath(newPath);
    }

    /// <summary>
    /// Gets the root path for the current store path, stop before the first wildcard segment.
    /// Returns an empty string when the wildcard appears before any directory separator.
    /// </summary>
    /// <returns>The root path extracted from <c>Path</c>.</returns>
    public string GetRootPath()
    {
        string path = Build();
        return StorePathTool.GetRootPath(path);
    }

    /// <summary>
    /// Removes the configured base path prefix from a path when present.
    /// </summary>
    /// <remarks>Uses ordinal matching and removes the prefix only when the path starts with the base path
    /// followed by '/'. If the base path is null or empty, returns the original path.</remarks>
    /// <param name="path">Path to evaluate and trim relative to the configured base path.</param>
    /// <returns>The path without the base path prefix, an empty string when the path equals the base path, or the original path
    /// when no matching prefix exists.</returns>
    public string RemoveBasePath(string path)
    {
        if (BasePath is null || BasePath.Length == 0) return path;
        if (path == BasePath) return string.Empty;
        return path.StartsWith(BasePath + "/", StringComparison.OrdinalIgnoreCase) ? path[(BasePath.Length + 1)..] : path;
    }
}
