using Toolbox.Tools;

namespace Toolbox.Data;

public class SchemaItemData
{
    public SchemaItemData(ModelEditor editor, string text, string icon, string jsonPath)
    {
        Editor = editor;
        Text = text.NotEmpty();
        Icon = icon.NotEmpty();
        JsonPath = jsonPath.NotEmpty();
    }

    public SchemaItemKind Kind { get; init; } = SchemaItemKind.Property;
    public ModelEditor Editor { get; init; } = ModelEditor.Text;
    public string Text { get; init; } = null!;
    public string Icon { get; init; } = null!;

    /// <summary>
    /// .net configuration bind path
    /// Collections are specified with "*", examples include "Images:*:ImageKey" for a list of images, or "Images:*:Tags:*" for a list of tags on each image.
    /// </summary>
    public string JsonPath { get; init; }

    public string? Description { get; init; } = null!;
    public bool IsRequired { get; init; }
    public bool IsReadOnly { get; init; }
    public string? Style { get; init; }
    public string? DropdownName { get; init; }
    public string? ErrorMessage { get; init; }
    public Type? DataType { get; init; }
    public int? MaxLength { get; init; }
    public IReadOnlyList<string>? Options { get; init; }
}
