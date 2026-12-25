namespace Toolbox.Data;

public enum SchemaItemKind
{
    Property,                       // Scalar value (string, number, date, enum, ...)
    Object,                         // Nested object, children are its "Model*" attributed properties
    Collection,                     // List or dictionary, children are its items
    CollectionItem,                 // Item of a collection, scalar or object
}
