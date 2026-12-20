using Toolbox.Tools;

namespace Toolbox.Data;

public enum FieldWidth
{
    Full,
    Half,
    Third,
    Quarter,
}

public static class FieldWidthTool
{
    public static int GetSizeDetails(this FieldWidth subject) => subject switch
    {
        FieldWidth.Full => 12,
        FieldWidth.Half => 6,
        FieldWidth.Third => 4,
        FieldWidth.Quarter => 3,
        _ => throw new ArgumentException($"Unknown FieldWidth: {subject}"),
    };
}

public record InputSection
{
    public string Title { get; init; } = null!;
    public IReadOnlyList<InputElement> Elements { get; init; } = [];
}

public record InputElement
{
    public InputElement((string typeName, string propertyName) identity, FieldWidth fieldWidth = FieldWidth.Half, string? style = null)
    {
        (TypeName, PropertyName) = identity.NotNull();
        TypeName.NotEmpty();
        PropertyName.NotEmpty();
        FieldWidth = fieldWidth;
        Style = style;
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
    /// Field width on the form
    /// </summary>
    public FieldWidth FieldWidth { get; }

    /// <summary>
    /// Style for the input
    /// </summary>
    public string? Style { get; init; }

    /// <summary>
    /// Field is read-only
    /// </summary>
    public bool IsReadOnly { get; init; }
}