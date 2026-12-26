using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json.Serialization;
using Toolbox.Extensions;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.Data;

/// <summary>
/// Builds and caches the schema tree of a type from its "Model*" attributed properties.
/// The schema is built from the type only (no instance), so it is built once per type and shared.
/// 
/// Builds the schema tree of type T from its properties that are decorated with "Model*" attributes
/// (<see cref="ModelTitleAttribute"/>, <see cref="ModelEditorAttribute"/>).
///
/// The schema is built from the type only (no instance), is built once per type and cached; callers must not modify the
/// returned tree. Use <see cref="JsonDataStore"/> to read, add or remove values (e.g. collection items) of an instance.
///
/// The root node has no value; its children are the top-level properties of T ordered by <see cref="ModelEditorAttribute.Order"/>.
/// Nested objects become nodes whose children are their properties. Collections (array, list, dictionary) have a single
/// <see cref="SchemaItemKind.CollectionItem"/> child addressed by "*" that describes every item of the collection.
///
/// <see cref="SchemaItemData.JsonPath"/> uses the .NET configuration binding style, same as <see cref="JsonDataStore"/>.
///
/// "ProductKey" - property off the root
/// "Images" - collection
/// "Images:*" - any item of the collection
/// "Images:*:ImageKey" - property of any item
/// "Images:*:Tags:*" - any tag of any image
///
/// Recursive types are stopped at the type level, a type that is already being expanded higher up in the tree
/// is added as a node but its children are not expanded.
/// </summary>
public static class SchemaTypeBuilder
{
    public const string Wildcard = "*";

    private static readonly ConcurrentDictionary<Type, TreeNode<SchemaItemData>> _schemaCache = new();
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> _propertyCache = new();

    private static readonly IReadOnlyDictionary<SchemaItemKind, string> _icons = new Dictionary<SchemaItemKind, string>
    {
        [SchemaItemKind.Property] = "label",
        [SchemaItemKind.Object] = "data_object",
        [SchemaItemKind.Collection] = "list",
        [SchemaItemKind.CollectionItem] = "folder",
    };

    // Only root schemas are cached, a nested type's sub-tree depends on its ancestors (recursive type stop)
    public static TreeNode<SchemaItemData> Build<T>() => _schemaCache.GetOrAdd(typeof(T), static t => Create(t));

    public static TreeNode<SchemaItemData> Build(Type type) => _schemaCache.GetOrAdd(type.NotNull(), static t => Create(t));

    private static TreeNode<SchemaItemData> Create(Type type)
    {
        var root = new TreeNode<SchemaItemData>();
        var expanding = new HashSet<Type> { type };

        AddProperties(root, type, null, expanding);
        return root;
    }

    // Nodes are always created through parent.Add(value) so every node's Parent is the live parent node
    private static void AddProperties(TreeNode<SchemaItemData> parent, Type type, string? path, HashSet<Type> expanding)
    {
        foreach (PropertyInfo property in GetModelProperties(Nullable.GetUnderlyingType(type) ?? type))
        {
            AddProperty(parent, property, Combine(path, GetJsonName(property)), expanding);
        }
    }

    private static void AddProperty(TreeNode<SchemaItemData> parent, PropertyInfo property, string path, HashSet<Type> expanding)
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
        AddChildren(node, kind, type, editor, expanding);
    }

    private static void AddChildren(TreeNode<SchemaItemData> node, SchemaItemKind kind, Type type, ModelEditorAttribute? editor, HashSet<Type> expanding)
    {
        if (kind == SchemaItemKind.Property) return;

        // Type-level stop for recursive types, a type already being expanded higher up is not expanded again
        if (!expanding.Add(type)) return;

        try
        {
            switch (kind)
            {
                case SchemaItemKind.Object:
                    AddProperties(node, type, node.Value.NotNull().JsonPath, expanding);
                    break;

                case SchemaItemKind.Collection:
                    AddCollectionItem(node, GetElementType(type), editor, expanding);
                    break;
            }
        }
        finally
        {
            expanding.Remove(type);
        }
    }

    private static void AddCollectionItem(TreeNode<SchemaItemData> parent, Type elementType, ModelEditorAttribute? editor, HashSet<Type> expanding)
    {
        SchemaItemData collection = parent.Value.NotNull();
        SchemaItemKind elementKind = GetKind(elementType);
        bool isScalar = elementKind == SchemaItemKind.Property;

        var data = new SchemaItemData(isScalar ? GetEditor(elementType, editor?.Options) : ModelEditor.None, $"{collection.Text} [{Wildcard}]", _icons[SchemaItemKind.CollectionItem], Combine(collection.JsonPath, Wildcard))
        {
            Kind = SchemaItemKind.CollectionItem,
            DataType = elementType,
            IsReadOnly = collection.IsReadOnly,
            Style = collection.Style,
            MaxLength = isScalar ? collection.MaxLength : null,
            Options = isScalar ? GetOptions(elementType, editor?.Options) : null,
        };

        TreeNode<SchemaItemData> node = parent.Add(data);
        AddChildren(node, elementKind, elementType, editor, expanding);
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
