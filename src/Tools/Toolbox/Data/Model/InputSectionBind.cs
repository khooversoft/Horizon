using System.Globalization;
using System.Reflection;
using Toolbox.Extensions;
using Toolbox.Tools;

namespace Toolbox.Data;

/// <summary>
/// Input section with its elements bound to properties of <typeparamref name="T"/>
/// </summary>
public sealed class InputSectionBind<T>
{
    public InputSectionBind(InputSection section, IReadOnlyList<InputElementBind<T>> elements)
    {
        Section = section.NotNull();
        Elements = elements.NotNull();
    }

    public InputSection Section { get; }
    public string Title => Section.Title;
    public IReadOnlyList<InputElementBind<T>> Elements { get; }
}

/// <summary>
/// Input element bound to the property of <typeparamref name="T"/> and its optional <see cref="PropertySchema"/>
/// </summary>
public sealed class InputElementBind<T>
{
    public InputElementBind(InputElement element, PropertyInfo propertyInfo, PropertySchema? property)
    {
        Element = element.NotNull();
        PropertyInfo = propertyInfo.NotNull();
        Property = property;

        Title = property?.Title ?? StringTool.WordBreakToString(propertyInfo.Name);
    }

    public InputElement Element { get; }
    public PropertyInfo PropertyInfo { get; }
    public PropertySchema? Property { get; }
    public string Title { get; }
    public string? Description => Property?.Description;
    public string? Style => Element.Style;
    public ModelEditor Editor => Property?.ModelEditor ?? ModelEditor.Text;
    public bool IsRequired => Property?.IsRequired ?? false;
    public bool IsPrimaryKey => Property?.IsPrimaryKey ?? false;
    public bool CanWrite => PropertyInfo.SetMethod?.IsPublic == true;
    public bool IsReadOnly => Element.IsReadOnly || Editor == ModelEditor.DisplayOnly || !CanWrite;
    public Type PropertyType => Nullable.GetUnderlyingType(PropertyInfo.PropertyType) ?? PropertyInfo.PropertyType;

    public object? GetValue(T item) => PropertyInfo.GetValue(item.NotNull());
    public string GetValueFormatted(T item) => GetValue(item).FormatValue(Editor) ?? string.Empty;

    /// <summary>
    /// Set the property value, converting <paramref name="value"/> to the property's type
    /// </summary>
    public void SetValue(T item, object? value)
    {
        CanWrite.Assert(x => x == true, _ => $"Property {PropertyInfo.Name} is not writable");
        PropertyInfo.SetValue(item.NotNull(), ConvertTo(value, PropertyInfo.PropertyType));
    }

    public bool IsRequiredSatisfied(T item) => !IsRequired || GetValue(item) switch
    {
        null => false,
        string s => s.IsNotEmpty(),
        _ => true,
    };

    private static object? ConvertTo(object? value, Type targetType)
    {
        Type underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;
        bool nullable = !targetType.IsValueType || Nullable.GetUnderlyingType(targetType) is not null;

        if (value is null || (value is string s && string.IsNullOrWhiteSpace(s) && underlying != typeof(string)))
        {
            return nullable ? null : Activator.CreateInstance(underlying);
        }

        if (underlying.IsInstanceOfType(value)) return value;

        return value switch
        {
            DateTime dt when underlying == typeof(DateTimeOffset) => new DateTimeOffset(dt),
            DateTime dt when underlying == typeof(DateOnly) => DateOnly.FromDateTime(dt),
            _ when underlying.IsEnum => Enum.Parse(underlying, value.ToString()!, ignoreCase: true),
            _ => Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture),
        };
    }
}
