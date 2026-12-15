using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Reflection;
using System.Text;
using Toolbox.Extensions;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.Data;


/// <summary>
/// Provides model properties and grid properties for a specified type.
/// </summary>
/// <typeparam name="T">The type whose model properties are collected.</typeparam>
public class ModelPropertyCollection<T>
{
    private static IReadOnlyList<ModelProperty> _properties = ModelPropertyTool.GetModelProperties<T>();

    public IReadOnlyList<ModelProperty> Grid => _properties.Where(x => x.Grid is not null).OrderBy(x => x.Grid.NotNull().Order).ToArray();
    public IReadOnlyList<ModelProperty> Identity => _properties.Where(x => x.Identity is not null).ToArray();
    public IReadOnlyList<ModelProperty> Editor => _properties.Where(x => x.Editor is not null).ToArray();
}


/// <summary>
/// Property on a model that is decorated with <see cref="ModelAttribute"/>
/// </summary>
public sealed class ModelProperty
{
    private static FrozenSet<string> _validAttributes = new[]
    {
        typeof(ModelIdentityAttribute).Name,
        typeof(ModelTitleAttribute).Name,
        typeof(ModelEditorAttribute).Name,
        typeof(ModelGridAttribute).Name
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    public ModelProperty(PropertyInfo propertyInfo, IEnumerable<Attribute> attribute)
    {
        PropertyInfo = propertyInfo.NotNull();
        Map.AddRange(attribute.Where(x => _validAttributes.Contains(x.GetType().Name)));
    }

    public PropertyInfo PropertyInfo { get; }
    public PropertyMap Map { get; } = new PropertyMap(StringComparer.OrdinalIgnoreCase);
    public ModelIdentityAttribute? Identity => Map.TryGetValue<ModelIdentityAttribute>(out var modelIdentity) ? modelIdentity : null;
    public ModelTitleAttribute? TitleAttribute => Map.TryGetValue<ModelTitleAttribute>(out var modelTitle) ? modelTitle : null;
    public ModelEditorAttribute? Editor => Map.TryGetValue<ModelEditorAttribute>(out var modelEditor) ? modelEditor : null;
    public ModelGridAttribute? Grid => Map.TryGetValue<ModelGridAttribute>(out var modelGrid) ? modelGrid : null;

    public string Title => Map.TryGetValue<ModelTitleAttribute>(out var modelTitle) && modelTitle.Title.IsNotEmpty()
        ? modelTitle.Title
        : StringTool.WordBreakToString(PropertyInfo.Name);

    public object? GetValue(object item) => PropertyInfo.GetValue(item.NotNull());

    public string GetValueFormatted(object item)
    {
        var value =  PropertyInfo.GetValue(item.NotNull());

        if( Editor?.Editor == ModelEditor.MoneyMD2 && value is int cents)
        {
            return (cents / 100.0).ToString("C2");
        }

        return value?.ToString() ?? string.Empty;
    }

    public void SetValue(object item, object? value) => PropertyInfo.SetValue(item.NotNull(), value);
}

public static class ModelPropertyTool
{
    /// <summary>
    /// All public instance properties marked with <see cref="ModelAttribute"/>, in declaration order
    /// </summary>
    public static IReadOnlyList<ModelProperty> GetModelProperties<T>() => typeof(T)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(x => x.CanRead && x.GetIndexParameters().Length == 0)
        .Select(x => new ModelProperty(
            x,
            x.GetCustomAttributes(inherit: true).OfType<Attribute>())
        ).ToArray();
}
