using Toolbox.Tools;

namespace Toolbox.Data;

public class SchemaItemDataBuilder
{
    public ModelEditor Editor { get; set; } = ModelEditor.Text;
    public string? Text { get; set; }
    public string? Icon { get; set; }
    public string? JsonPath { get; set; }
    public string? Description { get; set; }
    public bool IsRequired { get; set; }
    public bool IsReadOnly { get; set; }
    public string? Style { get; set; }
    public string? DropdownName { get; set; }
    public string? ErrorMessage { get; set; }

    public SchemaItemDataBuilder SetEditor(ModelEditor editor) { Editor = editor; return this; }
    public SchemaItemDataBuilder SetText(string text) { Text = text.NotEmpty(); return this; }
    public SchemaItemDataBuilder SetIcon(string icon) { Icon = icon.NotEmpty(); return this; }
    public SchemaItemDataBuilder SetJsonPath(string jsonPath) { JsonPath = jsonPath.NotEmpty(); return this; }
    public SchemaItemDataBuilder SetDescription(string description) { Description = description; return this; }
    public SchemaItemDataBuilder SetIsRequired(bool isRequired) { IsRequired = isRequired; return this; }
    public SchemaItemDataBuilder SetIsReadOnly(bool isReadOnly) { IsReadOnly = isReadOnly; return this; }
    public SchemaItemDataBuilder SetStyle(string style) { Style = style; return this; }
    public SchemaItemDataBuilder SetDropdownName(string dropdownName) { DropdownName = dropdownName; return this; }
    public SchemaItemDataBuilder SetErrorMessage(string errorMessage) { ErrorMessage = errorMessage; return this; }

    public SchemaItemData Build()
    {
        Text.NotEmpty();
        Icon.NotEmpty();
        JsonPath.NotEmpty();

        return new SchemaItemData(Editor, Text, Icon, JsonPath)
        {
            Description = Description,
            IsRequired = IsRequired,
            IsReadOnly = IsReadOnly,
            Style = Style,
            DropdownName = DropdownName,
            ErrorMessage = ErrorMessage
        };
    }
}