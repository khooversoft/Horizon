namespace Toolbox.Data;

public enum ModelEditor
{
    None,                           // Not displayed
    DisplayOnly,                    // Display only, not editable
    Text,                           // Text
    TextBox,                        // Multi-line Text
    Email,                          // Email format
    Phone,                          // Phone format
    Password,                       // Password format
    Date,                           // Date only format
    DateTime,                       // DateTime format
    Number,                         // Number format
    Checkbox,                       // Check property
    MoneyMD2,                       // Money format with 2 decimal places
    DropDown,                      // Drop down list
}


public static class ModelEditorTool
{
    public static string? FormatValue(this object? value, ModelEditor editor)
    {
        if (editor == ModelEditor.MoneyMD2 && value is int cents)
        {
            return (cents / 100.0).ToString("C2");
        }

        return value?.ToString();
    }
}