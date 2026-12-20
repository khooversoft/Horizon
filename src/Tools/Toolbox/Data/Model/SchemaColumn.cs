using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.Data;

/// <summary>
/// Defines a column in a grid for a schemaS
/// </summary>
public record SchemaColumn
{
    public SchemaColumn(string typeName, string propertyName, int order = -1, string? style = null, string? title = null)
    {
        TypeName = typeName.NotEmpty();
        PropertyName = propertyName.NotEmpty();
        Order = order;
        Style = style;
        Title = title;
    }

    public SchemaColumn((string typeName, string propertyName) identity, int order = -1, string? style = null, string? title = null)
    {
        (TypeName, PropertyName) = identity.NotNull();
        TypeName.NotEmpty();
        PropertyName.NotEmpty();

        Order = order;
        Style = style;
        Title = title;
    }

    /// <summary>
    /// Full type name of T
    /// </summary>
    public string TypeName { get; init; } = null!;

    /// <summary>
    /// Property name on the T
    /// </summary>
    public string PropertyName { get; init; } = null!;

    /// <summary>
    /// Display order in Grid's columns
    /// </summary>
    public int Order { get; init; } = -1;  // -1 is not displayed

    /// <summary>
    /// Style of column
    /// </summary>
    public string? Style { get; init; }

    /// <summary>
    /// Title of column
    /// </summary>
    public string? Title { get; init; }
}
