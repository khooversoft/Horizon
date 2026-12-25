using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using Toolbox.Extensions;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.Data;

/// <summary>
/// Builds a tree that represents the properties of a T value that are decorated with "Model*" attributes
/// (<see cref="ModelTitleAttribute"/>, <see cref="ModelEditorAttribute"/>).
///
/// The root node has no value; its children are the top-level properties of T ordered by <see cref="ModelEditorAttribute.Order"/>.
/// Nested objects and collections become nodes whose children are their properties or items. Collection items are
/// built from the data value, so each item gets its own node.
///
/// <see cref="SchemaItemData.JsonPath"/> uses the .NET configuration binding style, same as <see cref="JsonDataStore"/>.
///
/// "ProductKey" - property off the root
/// "Images" - collection
/// "Images:0" - item 0 of the collection
/// "Images:0:ImageKey" - property of item 0
/// </summary>
public class SchemaItemDataBuilder<T> where T : class
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> _propertyCache = new();
    private static readonly char[] _delimiters = [':', '/'];

    private readonly Dictionary<SchemaItemKind, string> _icons = new()
    {
        [SchemaItemKind.Property] = "label",
        [SchemaItemKind.Object] = "data_object",
        [SchemaItemKind.Collection] = "list",
        [SchemaItemKind.CollectionItem] = "folder",
    };

    public SchemaItemDataBuilder<T> SetIcon(SchemaItemKind kind, string icon) { _icons[kind] = icon.NotEmpty(); return this; }

    public TreeNode<SchemaItemData> Build(T dataValue)
    {
        dataValue.NotNull();

        var root = new TreeNode<SchemaItemData>();
        var visiting = new HashSet<object>(ReferenceEqualityComparer.Instance) { dataValue };

        AddProperties(root, typeof(T), dataValue, null, visiting);
        return root;
    }

    // Nodes are always created through parent.Add(value) so every node's Parent is the live parent node
    private void AddProperties(TreeNode<SchemaItemData> parent, Type type, object value, string? path, HashSet<object> visiting)
    {
        foreach (PropertyInfo property in GetModelProperties(type))
        {
            string propertyPath = Combine(path, GetJsonName(property));
            AddProperty(parent, property, property.GetValue(value), propertyPath, visiting);
        }
    }

    private void AddProperty(TreeNode<SchemaItemData> parent, PropertyInfo property, object? value, string path, HashSet<object> visiting)
    {
        ModelTitleAttribute? title = property.GetCustomAttribute<ModelTitleAttribute>();
        ModelEditorAttribute? editor = property.GetCustomAttribute<ModelEditorAttribute>();
        Type type = property.PropertyType;
        SchemaItemKind kind = GetKind(type);

        var data = new SchemaItemData(kind == SchemaItemKind.Property ? GetEditor(type, editor?.Options) : ModelEditor.None, title?.Title ?? property.Name, _icons[kind], path)
        {
            Kind = kind,
            DataType = type,
            Description = title?.Description,
            IsRequired = editor?.IsRequired ?? false,
            IsReadOnly = (editor?.IsReadOnly ?? false) || property.SetMethod?.IsPublic != true,
            Style = editor?.Style,
            MaxLength = editor is { MaxLength: > 0 } ? editor.MaxLength : null,
            Options = kind == SchemaItemKind.Property ? GetOptions(type, editor?.Options) : null,
        };

        TreeNode<SchemaItemData> node = parent.Add(data);
        AddChildren(node, kind, type, value, editor, visiting);
    }

    private void AddChildren(TreeNode<SchemaItemData> node, SchemaItemKind kind, Type type, object? value, ModelEditorAttribute? editor, HashSet<object> visiting)
    {
        if (value is null || kind == SchemaItemKind.Property) return;

        // Guard against reference cycles in the data value
        if (!visiting.Add(value)) return;

        try
        {
            SchemaItemData data = node.Value.NotNull();

            switch (kind)
            {
                case SchemaItemKind.Object:
                    AddProperties(node, type, value, data.JsonPath, visiting);
                    break;

                case SchemaItemKind.Collection:
                    Type elementType = GetElementType(type);
                    foreach ((string segment, object? item) in ListItems(value))
                    {
                        AddCollectionItem(node, elementType, segment, item, editor, visiting);
                    }
                    break;
            }
        }
        finally
        {
            visiting.Remove(value);
        }
    }

    private void AddCollectionItem(TreeNode<SchemaItemData> parent, Type elementType, string segment, object? item, ModelEditorAttribute? editor, HashSet<object> visiting)
    {
        SchemaItemData collection = parent.Value.NotNull();
        SchemaItemKind elementKind = GetKind(elementType);
        bool isScalar = elementKind == SchemaItemKind.Property;

        var data = new SchemaItemData(isScalar ? GetEditor(elementType, editor?.Options) : ModelEditor.None, $"{collection.Text} [{segment}]", _icons[SchemaItemKind.CollectionItem], Combine(collection.JsonPath, segment))
        {
            Kind = SchemaItemKind.CollectionItem,
            DataType = elementType,
            IsReadOnly = collection.IsReadOnly,
            Style = collection.Style,
            MaxLength = isScalar ? collection.MaxLength : null,
            Options = isScalar ? GetOptions(elementType, editor?.Options) : null,
        };

        TreeNode<SchemaItemData> node = parent.Add(data);
        AddChildren(node, elementKind, elementType, item, editor, visiting);
    }

    private static IEnumerable<(string Segment, object? Item)> ListItems(object value)
    {
        if (value is IDictionary dictionary)
        {
            foreach (DictionaryEntry entry in dictionary)
            {
                string? key = Convert.ToString(entry.Key, CultureInfo.InvariantCulture);

                // Keys that are not valid path segments cannot be addressed by a path
                if (string.IsNullOrEmpty(key) || key.IndexOfAny(_delimiters) >= 0) continue;
                yield return (key, entry.Value);
            }

            yield break;
        }

        int index = 0;
        foreach (object? item in (IEnumerable)value)
        {
            yield return (index.ToString(CultureInfo.InvariantCulture), item);
            index++;
        }
    }

    private static IReadOnlyList<PropertyInfo> GetModelProperties(Type type) => _propertyCache.GetOrAdd(type, static t => t
        .ListGetProperties()
        .Where(x => x.IsDefined(typeof(ModelTitleAttribute)) || x.IsDefined(typeof(ModelEditorAttribute)))
        .Where(x => x.GetCustomAttribute<JsonIgnoreAttribute>() is not { Condition: JsonIgnoreCondition.Always })
        .Select(x => (Property: x, Order: x.GetCustomAttribute<ModelEditorAttribute>()?.Order ?? -1))
        .OrderBy(x => x.Order < 0 ? int.MaxValue : x.Order)
        .ThenBy(x => x.Property.MetadataToken)
        .Select(x => x.Property)
        .ToArray());

    private static string GetJsonName(PropertyInfo property) =>
        property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? property.Name;

    private static string Combine(string? path, string segment) => path is null ? segment : $"{path}:{segment}";

    private static SchemaItemKind GetKind(Type type) => type switch
    {
        _ when IsScalar(type) => SchemaItemKind.Property,
        _ when typeof(IEnumerable).IsAssignableFrom(type) => SchemaItemKind.Collection,
        _ => SchemaItemKind.Object,
    };

    private static bool IsScalar(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        return type.IsPrimitive ||
            type.IsEnum ||
            type == typeof(string) ||
            type == typeof(decimal) ||
            type == typeof(DateTime) ||
            type == typeof(DateTimeOffset) ||
            type == typeof(DateOnly) ||
            type == typeof(TimeOnly) ||
            type == typeof(TimeSpan) ||
            type == typeof(Guid) ||
            type == typeof(Uri) ||
            type == typeof(byte[]);
    }

    private static Type GetElementType(Type type)
    {
        if (type.IsArray) return type.GetElementType().NotNull();

        Type[] interfaces = type.IsInterface ? [type, .. type.GetInterfaces()] : type.GetInterfaces();

        Type? dictionary = interfaces.FirstOrDefault(x => x.IsGenericType &&
            (x.GetGenericTypeDefinition() == typeof(IDictionary<,>) || x.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>)));
        if (dictionary is not null) return dictionary.GetGenericArguments()[1];

        Type? enumerable = interfaces.FirstOrDefault(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IEnumerable<>));
        return enumerable?.GetGenericArguments()[0] ?? typeof(object);
    }

    private static ModelEditor GetEditor(Type type, string[]? options)
    {
        if (options is { Length: > 0 }) return ModelEditor.DropDown;

        type = Nullable.GetUnderlyingType(type) ?? type;

        return type switch
        {
            _ when type.IsEnum => ModelEditor.DropDown,
            _ when type == typeof(bool) => ModelEditor.Checkbox,
            _ when type == typeof(DateTime) || type == typeof(DateTimeOffset) => ModelEditor.DateTime,
            _ when type == typeof(DateOnly) => ModelEditor.Date,
            _ when IsNumber(type) => ModelEditor.Number,
            _ => ModelEditor.Text,
        };
    }

    private static IReadOnlyList<string>? GetOptions(Type type, string[]? options)
    {
        if (options is { Length: > 0 }) return options.ToArray();

        type = Nullable.GetUnderlyingType(type) ?? type;
        return type.IsEnum ? Enum.GetNames(type) : null;
    }

    private static bool IsNumber(Type type) =>
        type == typeof(byte) || type == typeof(sbyte) ||
        type == typeof(short) || type == typeof(ushort) ||
        type == typeof(int) || type == typeof(uint) ||
        type == typeof(long) || type == typeof(ulong) ||
        type == typeof(float) || type == typeof(double) ||
        type == typeof(decimal);
}
