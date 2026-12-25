using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Toolbox.Tools;

/// <summary>
/// Thread-safe JSON data store bound to a model type, see <see cref="JsonDataStore"/>.
/// </summary>
public class JsonDataStore<T> : JsonDataStore where T : class
{
    public JsonDataStore(JsonNode jsonNode, JsonSerializerOptions? options = null) : base(jsonNode, options) { }
    public JsonDataStore(T model, JsonSerializerOptions? options = null) : base(ToNode(model, options), options) { }

    /// <summary>Deserializes the current tree into a new model instance.</summary>
    public T? Save() => Read(root => root.Deserialize<T>(Options));

    private static JsonNode ToNode(T model, JsonSerializerOptions? options) =>
        JsonSerializer.SerializeToNode(model.NotNull(), options ?? Json.JsonSerializerOptions).NotNull();
}