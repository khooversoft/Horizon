using System.Diagnostics.CodeAnalysis;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.Data;

/// <summary>
/// Schema tree of a T value built from the "Model*" attributes on its properties, see <see cref="SchemaItemDataBuilder{T}"/>.
///
/// The tree is built once by the constructor and is immutable afterwards; this store never changes it and
/// callers must not modify <see cref="Root"/> or its nodes. Because it is never modified, all members are thread-safe.
///
/// Paths use the same addressing as .NET configuration binding and <see cref="JsonDataStore"/>; ':' is the delimiter
/// ('/' is also accepted), names are matched case-insensitively (exact match first) and collection items are
/// addressed by zero-based index (or key for dictionaries). For example "Images:0:ImageKey".
/// </summary>
public class SchemaDataStore<T> where T : class
{
    private static readonly char[] _delimiters = [':', '/'];

    public SchemaDataStore(T dataValue) : this(dataValue, new SchemaItemDataBuilder<T>()) { }

    public SchemaDataStore(T dataValue, SchemaItemDataBuilder<T> builder)
    {
        DataValue = dataValue.NotNull();
        Root = builder.NotNull().Build(dataValue);
        Nodes = Flatten(Root).ToArray();
    }

    /// <summary>Root node (no value); its children are the top-level properties of T.</summary>
    public TreeNode<SchemaItemData> Root { get; }

    public T DataValue { get; }

    /// <summary>All nodes, excluding the root, in depth-first (pre-order) order.</summary>
    public IReadOnlyList<TreeNode<SchemaItemData>> Nodes { get; }

    public int Count => Nodes.Count;

    public bool Exists(string path) => TryFind(path, out _);

    /// <summary>Returns the node at the path, or null if not found.</summary>
    public TreeNode<SchemaItemData>? Find(string path) => TryFind(path, out TreeNode<SchemaItemData>? node) ? node : null;

    /// <summary>Returns the schema item at the path, or null if not found.</summary>
    public SchemaItemData? GetItem(string path) => Find(path)?.Value;

    public bool TryFind(string path, [NotNullWhen(true)] out TreeNode<SchemaItemData>? node)
    {
        string[] segments = ParsePath(path);
        node = Root;

        foreach (string segment in segments)
        {
            node = FindChild(node, segment);
            if (node is null) return false;
        }

        return true;
    }

    /// <summary>Returns the child nodes of the node at the path, or of the root if the path is null or empty.</summary>
    public IReadOnlyList<TreeNode<SchemaItemData>> List(string? path = null)
    {
        if (string.IsNullOrEmpty(path)) return Root.Children.ToArray();

        return TryFind(path, out TreeNode<SchemaItemData>? node) ? node.Children.ToArray() : [];
    }

    private static TreeNode<SchemaItemData>? FindChild(TreeNode<SchemaItemData> parent, string segment) =>
        parent.Children.FirstOrDefault(x => string.Equals(GetSegment(x), segment, StringComparison.Ordinal)) ??
        parent.Children.FirstOrDefault(x => string.Equals(GetSegment(x), segment, StringComparison.OrdinalIgnoreCase));

    private static string GetSegment(TreeNode<SchemaItemData> node)
    {
        string jsonPath = node.Value.NotNull().JsonPath;
        return jsonPath[(jsonPath.LastIndexOf(':') + 1)..];
    }

    private static IEnumerable<TreeNode<SchemaItemData>> Flatten(TreeNode<SchemaItemData> node)
    {
        foreach (TreeNode<SchemaItemData> child in node.Children)
        {
            yield return child;

            foreach (TreeNode<SchemaItemData> descendant in Flatten(child))
            {
                yield return descendant;
            }
        }
    }

    private static string[] ParsePath(string path)
    {
        path.NotEmpty();

        return path
            .Split(_delimiters)
            .Assert(x => x.All(s => s.Length > 0), $"Invalid path, empty segment, path={path}");
    }
}
