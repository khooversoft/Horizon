using Toolbox.Tools;

namespace Toolbox.Data;

/// <summary>
/// Model edit context that uses Json data store for dynamic editing
/// 
/// Edit lifecycle support
/// 1) Model is serialized to JsonNode to be edit
/// 2) JsonDataStore implement data modification capabilities, edit, create, delete, and list
/// 3) Access to Json nodes or property using JsonPath
/// 4) Deserialize via "ToJson()" or "ToObject<T>()" functions to model record
/// external: "modify model record" in someway like add a new item to a collection
/// 5) Load the modified model record to JsonDataStore to continue editing
/// 
/// In edit lifecycle the json store will not add methods or add items to collections,
/// it will only modify existing items or properties. The model record will be responsible
/// for adding new items to collections and then load the modified model record to JsonDataStore
/// to continue editing.
/// 
/// </summary>
/// <typeparam name="T"></typeparam>
public record ModelEditContext<T> where T : class
{
    public ModelEditContext(T dataValue)
    {
        DataValue = dataValue.NotNull();
        Root = new JsonDataStore().Load(dataValue);
        Schema = new SchemaDataStore<T>();
    }

    public T DataValue { get; init; } = null!;
    public JsonDataStore Root { get; init; } = null!;
    public SchemaDataStore<T> Schema { get; init; } = null!;
}