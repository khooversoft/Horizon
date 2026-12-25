using Toolbox.Tools;

namespace Toolbox.Data;

/// <summary>
/// Defines the attributes of a property of a type
/// </summary>
public record PropertySchema
{
    public PropertySchema() { }

    public PropertySchema(
        string typeName,
        string propertyName,
        string title,
        string description,
        ModelEditor modelEditor = ModelEditor.Text,
        bool isRequired = false,
        bool isPrimaryKey = false,
        string? dropdownName = null)
    {
        TypeName = typeName.NotEmpty();
        PropertyName = propertyName.NotEmpty();
        Title = title.NotEmpty();
        Description = description.NotEmpty();
        ModelEditor = modelEditor;
        IsRequired = isRequired;
        IsPrimaryKey = isPrimaryKey;
        DropdownName = dropdownName;
    }

    public PropertySchema(
        (string typeName, string propertyName) identity,
        string title,
        string description,
        ModelEditor modelEditor = ModelEditor.Text,
        bool isRequired = false,
        bool isPrimaryKey = false,
        string? dropdownName = null)
    {
        (TypeName, PropertyName) = identity.NotNull();
        TypeName.NotEmpty();
        PropertyName.NotEmpty();

        Title = title.NotEmpty();
        Description = description.NotEmpty();
        ModelEditor = modelEditor;
        IsRequired = isRequired;
        IsPrimaryKey = isPrimaryKey;
        DropdownName = dropdownName;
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
    /// Edit title
    /// </summary>
    public string Title { get; init; } = null!;

    /// <summary>
    /// Help description
    /// </summary>
    public string Description { get; init; } = null!;

    /// <summary>
    /// Display and editor
    /// </summary>
    public ModelEditor ModelEditor { get; init; } = ModelEditor.Text;

    /// <summary>
    /// Is property required for add,save
    /// </summary>
    public bool IsRequired { get; init; }

    /// <summary>
    /// Is the property the primary key of the type
    /// </summary>
    public bool IsPrimaryKey { get; init; }

    /// <summary>
    /// Specifies which drop down to use in edit and display
    /// </summary>
    public string? DropdownName { get; init; }
}

