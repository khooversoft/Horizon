using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.Data;

public record SchemaEditContext<T> where T : class
{
    public SchemaEditContext(T dataValue)
    {
        DataValue = dataValue.NotNull();
        Root = new JsonDataStore<T>(dataValue);
        Schema = new SchemaDataStore<T>(dataValue);
    }

    public T DataValue { get; init; } = null!;
    public JsonDataStore<T> Root { get; init; } = null!;
    public SchemaDataStore<T> Schema { get; init; } = null!;
}