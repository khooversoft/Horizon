using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Toolbox.Tools;

/// <summary>
/// Thread-safe store over a single JSON tree for creating and editing JSON data of a serialized model.
/// Paths use the same addressing as .NET configuration binding; ':' is the delimiter ('/' is also accepted),
/// property names are matched case-insensitively and array elements are addressed by zero-based index.
///
/// Examples...
///
/// "JobName" - single property off the root
/// "MySettings:ConnectionString" - nested property
/// "MySettings:Servers:0:Name" - nested property array 0
/// "MySettings:Servers:0:Port"
/// "MySettings:Servers:1:Name" - nested property of array 1
///
/// The store owns a private copy of the tree. Every read returns a clone or a deserialized value, so callers
/// can never mutate the internal tree outside of the lock. Writes are validated before they are applied, so a
/// failed write never leaves partially created nodes behind.
/// </summary>
public partial class JsonDataStore
{
    private static readonly char[] _delimiters = [':', '/'];
    private readonly Lock _lock = new();
    private JsonNode _root;
    private JsonNode _original;

    public JsonDataStore(JsonNode jsonNode, JsonSerializerOptions? options = null)
    {
        jsonNode.NotNull();

        Options = options ?? Json.JsonSerializerOptions;
        _root = jsonNode.DeepClone();
        _original = _root.DeepClone();
    }

    /// <summary>Serializer options used to convert values to and from JSON nodes.</summary>
    public JsonSerializerOptions Options { get; }

    public bool IsModified
    {
        get { lock (_lock) return !JsonNode.DeepEquals(_original, _root); }
    }

    /// <summary>Returns a deep copy of the current tree.</summary>
    public JsonNode GetRoot()
    {
        lock (_lock) return _root.DeepClone();
    }

    public string ToJson()
    {
        lock (_lock) return _root.ToJsonString(Options);
    }

    /// <summary>Discards all changes, restoring the tree to the original (or last accepted) state.</summary>
    public void Cancel()
    {
        lock (_lock) _root = _original.DeepClone();
    }

    /// <summary>Makes the current tree the new original state; <see cref="IsModified"/> becomes false.</summary>
    public void AcceptChanges()
    {
        lock (_lock) _original = _root.DeepClone();
    }

    public bool Exists(string jsonPath)
    {
        string[] segments = ParsePath(jsonPath);
        lock (_lock) return TryFind(segments, out _);
    }

    public T? GetValue<T>(string jsonPath) => TryGetValue(jsonPath, out T? value) ? value : default;

    /// <summary>Returns true if the path exists; a JSON null value returns true with a default value.</summary>
    public bool TryGetValue<T>(string jsonPath, out T? value)
    {
        string[] segments = ParsePath(jsonPath);

        lock (_lock)
        {
            if (!TryFind(segments, out JsonNode? node))
            {
                value = default;
                return false;
            }

            value = node is null ? default : node.Deserialize<T>(Options);
            return true;
        }
    }

    /// <summary>Returns a deep copy of the node at the path, or null if not found.</summary>
    public JsonNode? SelectNode(string jsonPath)
    {
        string[] segments = ParsePath(jsonPath);
        lock (_lock) return TryFind(segments, out JsonNode? node) ? node?.DeepClone() : null;
    }

    /// <summary>Returns deep copies of the children (array elements or object property values) of the node at the path.</summary>
    public IReadOnlyList<JsonNode?> List(string jsonPath)
    {
        string[] segments = ParsePath(jsonPath);

        lock (_lock)
        {
            if (!TryFind(segments, out JsonNode? node)) return [];

            return node switch
            {
                JsonArray array => array.Select(x => x?.DeepClone()).ToArray(),
                JsonObject obj => obj.Select(x => x.Value?.DeepClone()).ToArray(),
                _ => [],
            };
        }
    }

    /// <summary>
    /// Creates or replaces the value at the path, creating intermediate objects/arrays as needed.
    /// For arrays, an index equal to the array count appends.
    /// </summary>
    public void SetValue(string jsonPath, object? value)
    {
        string[] segments = ParsePath(jsonPath);
        JsonNode? node = ToNode(value);

        lock (_lock) Write(segments, node, WriteMode.Set);
    }

    /// <summary>
    /// Adds a new value at the path, creating intermediate objects/arrays as needed.
    /// Throws if an object property already exists. For arrays, the value is inserted at the index (count appends).
    /// </summary>
    public void AddNode(string jsonPath, object? value)
    {
        string[] segments = ParsePath(jsonPath);
        JsonNode? node = ToNode(value);

        lock (_lock) Write(segments, node, WriteMode.Add);
    }

    /// <summary>Removes the object property or array element at the path; returns false if not found.</summary>
    public bool RemoveNode(string jsonPath)
    {
        string[] segments = ParsePath(jsonPath);

        lock (_lock)
        {
            if (!TryFind(segments.AsSpan(0, segments.Length - 1), out JsonNode? parent)) return false;

            switch (parent)
            {
                case JsonObject obj:
                    string? key = FindKey(obj, segments[^1]);
                    return key is not null && obj.Remove(key);

                case JsonArray array when TryParseIndex(segments[^1], out int index) && index < array.Count:
                    array.RemoveAt(index);
                    return true;

                default:
                    return false;
            }
        }
    }

    /// <summary>Executes <paramref name="reader"/> against the live tree under the lock; the node must not escape.</summary>
    protected TResult Read<TResult>(Func<JsonNode, TResult> reader)
    {
        reader.NotNull();
        lock (_lock) return reader(_root);
    }

    private JsonNode? ToNode(object? value) => value switch
    {
        null => null,
        JsonNode node => node.DeepClone(),
        _ => JsonSerializer.SerializeToNode(value, value.GetType(), Options),
    };

    private bool TryFind(ReadOnlySpan<string> segments, out JsonNode? node)
    {
        node = _root;

        foreach (string segment in segments)
        {
            if (!TryGetChild(node, segment, out node)) return false;
        }

        return true;
    }

    private void Write(string[] segments, JsonNode? value, WriteMode mode)
    {
        // Dry run first so validation failures never leave partially created containers in the tree
        Walk(segments, value, mode, apply: false);
        Walk(segments, value, mode, apply: true);
    }

    private void Walk(string[] segments, JsonNode? value, WriteMode mode, bool apply)
    {
        JsonNode current = _root;

        for (int i = 0; i < segments.Length - 1; i++)
        {
            string segment = segments[i];

            if (TryGetChild(current, segment, out JsonNode? child) && child is not null)
            {
                if (child is not (JsonObject or JsonArray))
                    throw new ArgumentException($"Path segment '{segment}' is not an object or array, path={FormatPath(segments)}");

                current = child;
                continue;
            }

            JsonNode container = TryParseIndex(segments[i + 1], out _) ? new JsonArray() : new JsonObject();
            Put(current, segment, container, WriteMode.Set, apply, segments);
            current = container;
        }

        Put(current, segments[^1], value, mode, apply, segments);
    }

    private static void Put(JsonNode parent, string segment, JsonNode? value, WriteMode mode, bool apply, string[] segments)
    {
        switch (parent)
        {
            case JsonObject obj:
                string? key = FindKey(obj, segment);
                if (key is not null && mode == WriteMode.Add)
                    throw new ArgumentException($"Node already exists, path={FormatPath(segments)}");

                if (apply) obj[key ?? segment] = value;
                return;

            case JsonArray array:
                if (!TryParseIndex(segment, out int index))
                    throw new ArgumentException($"Path segment '{segment}' is not a valid array index, path={FormatPath(segments)}");

                if (index > array.Count)
                    throw new ArgumentException($"Array index {index} is out of range, count={array.Count}, path={FormatPath(segments)}");

                if (!apply) return;

                if (index == array.Count) array.Add(value);
                else if (mode == WriteMode.Add) array.Insert(index, value);
                else array[index] = value;
                return;

            default:
                throw new ArgumentException($"Parent of '{segment}' is not an object or array, path={FormatPath(segments)}");
        }
    }

    private static bool TryGetChild(JsonNode? parent, string segment, out JsonNode? child)
    {
        switch (parent)
        {
            case JsonObject obj when FindKey(obj, segment) is string key:
                child = obj[key];
                return true;

            case JsonArray array when TryParseIndex(segment, out int index) && index < array.Count:
                child = array[index];
                return true;

            default:
                child = null;
                return false;
        }
    }

    private static string? FindKey(JsonObject obj, string segment)
    {
        if (obj.ContainsKey(segment)) return segment;

        foreach (var item in obj)
        {
            if (string.Equals(item.Key, segment, StringComparison.OrdinalIgnoreCase)) return item.Key;
        }

        return null;
    }

    private static bool TryParseIndex(string segment, out int index) =>
        int.TryParse(segment, NumberStyles.None, CultureInfo.InvariantCulture, out index);

    private static string[] ParsePath(string jsonPath)
    {
        jsonPath.NotEmpty();

        return jsonPath
            .Split(_delimiters)
            .Assert(x => x.All(s => s.Length > 0), $"Invalid path, empty segment, jsonPath={jsonPath}");
    }

    private static string FormatPath(string[] segments) => string.Join(':', segments);

    private enum WriteMode { Set, Add }
}

