using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Toolbox.Tools;

namespace Toolbox.Data;

/// <summary>
/// Maintains a JSON data tree and tracks changes against an original state.
/// 
/// Load initialize the tree and sets the original state. Changes to the tree can be tracked with <see cref="IsModified"/>.
/// </summary>
public partial class JsonDataStore
{
    private JsonNode _root = new JsonObject();
    private JsonNode _original = new JsonObject();

    /// <summary>Serializer options used to convert values to and from JSON nodes.</summary>
    public JsonSerializerOptions Options { get; }


    /// <summary>
    /// Load json data and reset store
    /// All previous data will be lost
    /// </summary>
    public JsonDataStore Load(JsonNode jsonNode)
    {
        jsonNode.NotNull();

        lock (_lock)
        {
            _root = jsonNode.DeepClone();
            _original = _root.DeepClone();
            _checkpoints.Clear();
        }

        return this;
    }

    /// <summary>
    /// Load with serialized json data from instance of type
    /// All previous data will be lost
    /// </summary>
    public JsonDataStore Load<T>(T subject)
    {
        subject.NotNull();

        // Overload resolution binds derived node types (e.g. JsonObject) here, avoid a serializer round trip
        if (subject is JsonNode node) return Load(node);

        JsonNode jsonNode = JsonSerializer.SerializeToNode<T>(subject, Options).NotNull();
        return Load(jsonNode);
    }

    public string ToJson()
    {
        lock (_lock) return _root.ToJsonString(Options);
    }

    public T ToObject<T>()
    {
        lock (_lock) return _root.Deserialize<T>(Options) ?? throw new InvalidOperationException($"Failed to deserialize JSON to {typeof(T).FullName}");
    }

    /// <summary>Discards all changes, restoring the tree to the original (or last accepted) state.</summary>
    public void RestoreToOriginal()
    {
        lock (_lock) _root = _original.DeepClone();
    }

    /// <summary>Makes the current tree the new original state; <see cref="IsModified"/> becomes false.</summary>
    public void SetOriginalToRoot()
    {
        lock (_lock) _original = _root.DeepClone();
    }
}
