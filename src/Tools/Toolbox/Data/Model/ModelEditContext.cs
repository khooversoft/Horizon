using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Toolbox.Tools;

namespace Toolbox.Data;

/// <summary>
/// Model edit context that uses Json data store for dynamic editing
/// 
/// Edit lifecycle support
/// 1) Model is serialized to JsonNode to be edited (constructor)
/// 2) JsonDataStore implements data modification, <see cref="SetValue"/> modifies existing properties and collection items
/// 3) Access to properties and collection items using JsonPath (<see cref="Exists"/>, <see cref="GetValue"/>, <see cref="TryGetValue"/>)
/// 4) Deserialize via <see cref="ToJson"/> or <see cref="ToObject"/> functions to model record
/// external: "modify model record" in some way like add a new item to a collection
/// 5) Load the modified model record (<see cref="Load"/>, or <see cref="Update"/> for steps 4-5) to continue editing
/// 
/// In edit lifecycle the json store will not add properties that don't exist on T and will not add new items to
/// collections, it will only modify existing items or properties. The model record is responsible for adding (or
/// removing) items in collections and then loading the modified model record to continue editing.
///
/// <see cref="Load"/> resets all state, same as the constructor; the loaded model becomes the original state
/// (<see cref="IsModified"/> is false) and all checkpoints of <see cref="Store"/> are cleared.
/// <see cref="AcceptChanges"/> makes the current state the new original, <see cref="RejectChanges"/> restores it.
///
/// Paths use <see cref="JsonDataStore"/> addressing, collection items are addressed by zero-based index or dictionary key.
/// Writes are validated against T's serialization contract (property names, collection items and value types).
/// <see cref="Schema"/> describes the "Model*" attributed properties for editors. Individual operations are thread-safe,
/// but compound operations (<see cref="Update"/>, validation in <see cref="SetValue"/>) are not atomic.
/// </summary>
/// <typeparam name="T">Model type</typeparam>
public class ModelEditContext<T> where T : class
{
    private static readonly char[] _delimiters = [':', '/'];

    // Schema is immutable and built once per type, share it across contexts
    private static readonly SchemaDataStore<T> _schema = new();

    public ModelEditContext(T dataValue, JsonSerializerOptions? options = null)
    {
        dataValue.NotNull();
        Store = new JsonDataStore(options).Load(dataValue);
    }

    public JsonDataStore Store { get; }
    public SchemaDataStore<T> Schema => _schema;

    /// <summary>True if the model has changed since the start of the edit session or the last <see cref="AcceptChanges"/>.</summary>
    public bool IsModified => Store.IsModified;

    public T ToObject() => Store.ToObject<T>();
    public string ToJson() => Store.ToJson();

    /// <summary>
    /// Loads the (externally modified) model to continue editing. Resets all state, same as the constructor:
    /// the model becomes the original state (<see cref="IsModified"/> is false) and all checkpoints are cleared.
    /// </summary>
    public ModelEditContext<T> Load(T dataValue)
    {
        dataValue.NotNull();
        Store.Load(dataValue);
        return this;
    }

    /// <summary>
    /// Deserializes the current model, applies <paramref name="update"/> (e.g. add an item to a collection) and loads
    /// the result to continue editing, see <see cref="Load"/>.
    /// </summary>
    public ModelEditContext<T> Update(Func<T, T> update)
    {
        update.NotNull();

        T result = update(ToObject()).NotNull();
        return Load(result);
    }

    /// <summary>Makes the current model the original state; <see cref="IsModified"/> becomes false.</summary>
    public void AcceptChanges() => Store.SetOriginalToRoot();

    /// <summary>Discards all changes, restoring the model to the original state.</summary>
    public void RejectChanges() => Store.RestoreToOriginal();

    public IDisposable Checkpoint(string? id = null) => Store.Checkpoint(id);
    public void Restore(string? id = null) => Store.Restore(id);

    public bool Exists(string jsonPath) => Store.Exists(jsonPath);
    public TValue? GetValue<TValue>(string jsonPath) => Store.GetValue<TValue>(jsonPath);
    public bool TryGetValue<TValue>(string jsonPath, out TValue? value) => Store.TryGetValue(jsonPath, out value);

    /// <summary>Returns the schema item for a data path (e.g. "Images:0:ImageKey" resolves "Images:*:ImageKey"), or null if not found.</summary>
    public SchemaItemData? GetSchemaItem(string jsonPath) => Schema.GetItem(jsonPath);

    /// <summary>
    /// Modifies an existing property or collection item; the value must be convertible to the type of the property or item.
    ///
    /// The path must resolve to a property of T (or of its nested objects) or a collection item. A property of T that is
    /// not in the data (e.g. a null value omitted by the serializer) can be set when its parent object exists.
    /// Properties that don't exist on T and new collection items are never added, use <see cref="Update"/> to change
    /// the model's collections.
    /// </summary>
    public void SetValue(string jsonPath, object? value)
    {
        (string[] segments, Type dataType, bool isCollectionItem) = Resolve(jsonPath);
        string path = string.Join(':', segments);

        if (!Store.Exists(path) && (isCollectionItem || !ParentObjectExists(segments)))
            throw new ArgumentException($"Path does not exist, only existing properties and collection items can be modified, jsonPath={jsonPath}", nameof(jsonPath));

        VerifyType(jsonPath, value, dataType);
        Store.SetValue(path, value);
    }

    // Resolves the path against T's serialization contract, returns the path with the contract's property names
    // (so properties missing from the data are added with their json name) and the type of the property or collection item
    private (string[] Segments, Type DataType, bool IsCollectionItem) Resolve(string jsonPath)
    {
        string[] segments = ParsePath(jsonPath);
        Type type = typeof(T);
        bool isCollectionItem = false;

        for (int i = 0; i < segments.Length; i++)
        {
            JsonTypeInfo typeInfo = Store.Options.GetTypeInfo(type);

            switch (typeInfo.Kind)
            {
                case JsonTypeInfoKind.Object:
                    JsonPropertyInfo property = FindProperty(typeInfo, segments[i]) ??
                        throw new ArgumentException($"Property '{segments[i]}' does not exist on type={type.Name}, jsonPath={jsonPath}", nameof(jsonPath));

                    segments[i] = property.Name;
                    type = property.PropertyType;
                    isCollectionItem = false;
                    break;

                case JsonTypeInfoKind.Enumerable or JsonTypeInfoKind.Dictionary:
                    type = typeInfo.ElementType.NotNull();
                    isCollectionItem = true;
                    break;

                default:
                    throw new ArgumentException($"Path segment '{segments[i]}' is not valid, type={type.Name} is not an object or collection, jsonPath={jsonPath}", nameof(jsonPath));
            }
        }

        return (segments, type, isCollectionItem);
    }

    // Ignored properties ([JsonIgnore]) are in the contract without accessors, they are not part of the model's data
    private static JsonPropertyInfo? FindProperty(JsonTypeInfo typeInfo, string segment)
    {
        JsonPropertyInfo[] properties = typeInfo.Properties.Where(x => x.Get is not null || x.Set is not null).ToArray();

        return properties.FirstOrDefault(x => string.Equals(x.Name, segment, StringComparison.Ordinal)) ??
            properties.FirstOrDefault(x => string.Equals(x.Name, segment, StringComparison.OrdinalIgnoreCase));
    }

    private bool ParentObjectExists(string[] segments) =>
        segments.Length == 1 || Store.SelectNode(string.Join(':', segments[..^1])) is JsonObject;

    private static string[] ParsePath(string jsonPath)
    {
        jsonPath.NotEmpty();

        return jsonPath
            .Split(_delimiters)
            .Assert(x => x.All(s => s.Length > 0), $"Invalid path, empty segment, jsonPath={jsonPath}");
    }

    private void VerifyType(string jsonPath, object? value, Type dataType)
    {
        if (dataType.IsInstanceOfType(value)) return;

        try
        {
            JsonNode? node = value switch
            {
                null => null,
                JsonNode jsonNode => jsonNode,
                _ => JsonSerializer.SerializeToNode(value, value.GetType(), Store.Options),
            };

            object? result = node.Deserialize(dataType, Store.Options);
            if (result is null && dataType.IsValueType && Nullable.GetUnderlyingType(dataType) is null)
                throw new JsonException("Null is not a valid value");
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException or FormatException)
        {
            throw new ArgumentException($"Value is not compatible with type={dataType.Name}, jsonPath={jsonPath}", nameof(value), ex);
        }
    }
}