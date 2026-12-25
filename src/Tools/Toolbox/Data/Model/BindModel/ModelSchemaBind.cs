using System.Reflection;
using Toolbox.Extensions;
using Toolbox.Tools;

namespace Toolbox.Data;


/// <summary>
/// Binds a <see cref="ModelSchema"/> to a specified type, resolving property and grid column metadata.
/// </summary>
/// <typeparam name="T">The type whose model properties are collected.</typeparam>
public class ModelSchemaBind<T>
{
    public ModelSchemaBind(ModelSchema modelSchema)
    {
        ModelSchema = modelSchema.NotNull();
        string typeName = typeof(T).FullName.NotEmpty();

        var modelProperties = TypeTool<T>.ListGetProperties().ToDictionary(x => x.Name, StringComparer.Ordinal);

        var properties = modelSchema.Properties.Where(x => x.TypeName.EqualsIgnoreCase(typeName)).ToArray();
        VerifyProperties(properties.Select(x => x.PropertyName), modelProperties, "model schema", typeName);
        Schema = properties.ToDictionary(x => x.PropertyName, StringComparer.Ordinal);

        var columns = modelSchema.GridColumns.Where(x => x.TypeName.EqualsIgnoreCase(typeName)).ToArray();
        VerifyProperties(columns.Select(x => x.PropertyName), modelProperties, "table schema", typeName);
        Table = columns.ToDictionary(x => x.PropertyName, StringComparer.Ordinal);

        GridColumns = columns
            .Where(x => x.Order >= 0)
            .OrderBy(x => x.Order)
            .Select(x => new SchemaColumnBind<T>(x, modelProperties[x.PropertyName], Schema.TryGetValue(x.PropertyName, out var p) ? p : null))
            .ToArray();

        var sections = modelSchema.InputSections.OfType<InputSection>().ToArray();
        var inputElements = sections.SelectMany(x => x.Elements).Where(x => x.TypeName.EqualsIgnoreCase(typeName)).ToArray();
        VerifyProperties(inputElements.Select(x => x.PropertyName), modelProperties, "input sections", typeName);

        InputSections = sections
            .Select(section => new InputSectionBind<T>(section, section.Elements
                .Where(x => x.TypeName.EqualsIgnoreCase(typeName))
                .Select(x => new InputElementBind<T>(x, modelProperties[x.PropertyName], Schema.TryGetValue(x.PropertyName, out var p) ? p : null))
                .Where(x => x.Editor != ModelEditor.None)
                .ToArray()))
            .Where(x => x.Elements.Count > 0)
            .ToArray();
    }

    public ModelSchema ModelSchema { get; }
    public IReadOnlyDictionary<string, SchemaColumn> Table { get; }
    public IReadOnlyDictionary<string, PropertySchema> Schema { get; }

    /// <summary>
    /// Displayed grid columns (Order >= 0), sorted by <see cref="SchemaColumn.Order"/>
    /// </summary>
    public IReadOnlyList<SchemaColumnBind<T>> GridColumns { get; }

    /// <summary>
    /// Input sections, in schema order, with elements for <typeparamref name="T"/> (excluding <see cref="ModelEditor.None"/>)
    /// </summary>
    public IReadOnlyList<InputSectionBind<T>> InputSections { get; }

    private static void VerifyProperties(IEnumerable<string> propertyNames, IReadOnlyDictionary<string, PropertyInfo> modelProperties, string schemaName, string typeName)
    {
        var names = propertyNames.ToArray();

        var duplicates = names.GroupBy(x => x, StringComparer.Ordinal).Where(x => x.Count() > 1).Select(x => x.Key).ToArray();
        duplicates.Assert(x => x.Length == 0, x => $"Duplicate property name(s) {string.Join(", ", x)} found in {schemaName} for type {typeName}");

        var missing = names.Where(x => !modelProperties.ContainsKey(x)).ToArray();
        missing.Assert(x => x.Length == 0, x => $"Property name(s) {string.Join(", ", x)} in {schemaName} not found on type {typeName}");
    }
}


/// <summary>
/// Grid column bound to the property of <typeparamref name="T"/> and its optional <see cref="PropertySchema"/>
/// </summary>
public sealed class SchemaColumnBind<T>
{
    public SchemaColumnBind(SchemaColumn column, PropertyInfo propertyInfo, PropertySchema? property)
    {
        Column = column.NotNull();
        PropertyInfo = propertyInfo.NotNull();
        Property = property;

        Title = column.Title ?? property?.Title ?? StringTool.WordBreakToString(propertyInfo.Name);
    }

    public SchemaColumn Column { get; }
    public PropertyInfo PropertyInfo { get; }
    public PropertySchema? Property { get; }
    public string Title { get; }
    public string? Style => Column.Style;
    public ModelEditor Editor => Property?.ModelEditor ?? ModelEditor.Text;

    public object? GetValue(T item) => PropertyInfo.GetValue(item.NotNull());
    public string GetValueFormatted(T item) => GetValue(item).FormatValue(Editor) ?? string.Empty;
}