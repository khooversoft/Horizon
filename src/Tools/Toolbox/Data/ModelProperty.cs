using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using Toolbox.Tools;

namespace Toolbox.Data;

/// <summary>
/// Property on a model that is decorated with <see cref="ModelAttribute"/>
/// </summary>
public sealed class ModelProperty
{
    public ModelProperty(PropertyInfo propertyInfo, ModelAttribute attribute)
    {
        PropertyInfo = propertyInfo.NotNull();
        Attribute = attribute.NotNull();
        Title = ToTitle(propertyInfo.Name);
    }

    public PropertyInfo PropertyInfo { get; }
    public ModelAttribute Attribute { get; }
    public string Name => PropertyInfo.Name;
    public string Title { get; }
    public Type PropertyType => PropertyInfo.PropertyType;
    public bool CanWrite => PropertyInfo.CanWrite && PropertyInfo.SetMethod?.IsPublic == true;

    public object? GetValue(object item) => PropertyInfo.GetValue(item.NotNull());
    public void SetValue(object item, object? value) => PropertyInfo.SetValue(item.NotNull(), value);

    // "FirstName" -> "First Name"
    private static string ToTitle(string name)
    {
        var sb = new StringBuilder(name.Length + 4);
        for (int i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1])) sb.Append(' ');
            sb.Append(name[i]);
        }

        return sb.ToString();
    }
}

public static class ModelPropertyTool
{
    private static readonly ConcurrentDictionary<Type, IReadOnlyList<ModelProperty>> _cache = new();

    /// <summary>
    /// All public instance properties marked with <see cref="ModelAttribute"/>, in declaration order
    /// </summary>
    public static IReadOnlyList<ModelProperty> GetModelProperties(Type type) => _cache.GetOrAdd(type.NotNull(), t => t
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(x => x.CanRead && x.GetIndexParameters().Length == 0)
        .Select(x => (Property: x, Attribute: x.GetCustomAttribute<ModelAttribute>(inherit: true)))
        .Where(x => x.Attribute is not null)
        .OrderBy(x => x.Property.MetadataToken)
        .Select(x => new ModelProperty(x.Property, x.Attribute!))
        .ToArray());

    public static IReadOnlyList<ModelProperty> GetModelProperties<T>() => GetModelProperties(typeof(T));

    /// <summary>
    /// Grid columns, properties with HeaderNum >= 0 ordered by HeaderNum
    /// </summary>
    public static IReadOnlyList<ModelProperty> GetHeaderProperties<T>() => GetModelProperties<T>()
        .Where(x => x.Attribute.HeaderNum >= 0)
        .OrderBy(x => x.Attribute.HeaderNum)
        .ToArray();

    /// <summary>
    /// Identity properties used to lookup or create a record
    /// </summary>
    public static IReadOnlyList<ModelProperty> GetIdentityProperties<T>() => GetModelProperties<T>()
        .Where(x => x.Attribute.IsIdentity && x.Attribute.Editor != ModelEditor.None)
        .ToArray();

    /// <summary>
    /// Editable detail properties (not identity, not display only)
    /// </summary>
    public static IReadOnlyList<ModelProperty> GetDetailProperties<T>() => GetModelProperties<T>()
        .Where(x => !x.Attribute.IsIdentity && x.Attribute.Editor is not (ModelEditor.None or ModelEditor.DisplayOnly))
        .ToArray();

    /// <summary>
    /// Read-only properties
    /// </summary>
    public static IReadOnlyList<ModelProperty> GetDisplayOnlyProperties<T>() => GetModelProperties<T>()
        .Where(x => !x.Attribute.IsIdentity && x.Attribute.Editor == ModelEditor.DisplayOnly)
        .ToArray();

    /// <summary>
    /// Get value of the property with the specified HeaderNum, null if not found
    /// </summary>
    public static object? GetHeader<T>(this T item, int headerNum) where T : class
    {
        item.NotNull();

        ModelProperty? property = GetModelProperties(item.GetType())
            .FirstOrDefault(x => x.Attribute.HeaderNum == headerNum);

        return property?.GetValue(item);
    }
}
