using Toolbox.Types;

namespace Toolbox.Data;

public record PageEditSchema
{
    /// <summary>
    /// Resource Id is unique global identifier
    /// For type is "typeName:propertyName"
    /// </summary>
    public string ResourceId { get; init; } = null!;
    public bool IsReadonly { get; init; }
    public int Order { get; init; } = -1;
    public string Section { get; init; } = null!;
}


public record PropertyDropdown
{
    public string Name { get; init; } = null!;
    public IReadOnlyList<KeyValue<string>> Options { get; init; } = [];
}
