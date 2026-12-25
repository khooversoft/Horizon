namespace Toolbox.Data;

/// <summary>
/// Uses the Method's return type to figure out the editor or if its a collection
/// </summary>
[AttributeUsage(AttributeTargets.Property, Inherited = false, AllowMultiple = false)]
public class ModelEditorAttribute : Attribute
{
    public bool IsReadOnly { get; init; }
    public int Order { get; init; } = -1;
    public bool IsRequired { get; set; }
    public int MaxLength { get; set; } = -1;
    public string[]? Options { get; init; }
    public string? Style { get; init; }
}