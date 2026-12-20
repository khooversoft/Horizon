using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;
using Toolbox.Data;
using Toolbox.Extensions;
using Toolbox.Types;

namespace Toolbox.Data;

/// <summary>
/// Provides the schema / metadata for list, edit, create, etc... user interface
/// Used to drive standard UI and user interaction
/// Format and behavor abstraction
/// </summary>
public record ModelSchema
{
    /// <summary>
    /// Type property metadata
    /// </summary>
    public IReadOnlyList<PropertySchema> Properties { get; init; } = [];

    /// <summary>
    /// Supports favorite URIs
    /// </summary>
    public bool SupportFavorite { get; init; }

    /// <summary>
    /// Columns in a grid/list
    /// </summary>
    public IReadOnlyList<SchemaColumn> GridColumns { get; init; } = [];

    /// <summary>
    /// Row options for each row, normally edit, delete, view details, etc...
    /// </summary>
    public IReadOnlyList<KeyValue<string>> RowOptions { get; init; } = [];

    /// <summary>
    /// Input sections
    /// </summary>
    public IReadOnlyList<InputSection?> InputSections { get; init; } = [];
}

