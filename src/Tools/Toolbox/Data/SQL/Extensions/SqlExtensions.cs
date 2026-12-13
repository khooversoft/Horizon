// Copyright (c) KhooverSoft. All rights reserved.
// Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Globalization;
using Microsoft.Data.SqlClient;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.Data;

/// <summary>
/// Extensions for supporting reading and converting SQL data to .NET types
/// </summary>
public static class SqlExtensions
{
    /// <summary>
    /// Get value from SQL Data Reader
    /// </summary>
    /// <typeparam name="T">value type</typeparam>
    /// <param name="reader">SQL data reader</param>
    /// <param name="name">name of field</param>
    /// <param name="optional">if true, a missing column returns NotFound instead of throwing</param>
    /// <returns>converted value, or NotFound if the column is DBNull or (when optional) missing</returns>
    public static Option<T> Get<T>(this SqlDataReader reader, string name, bool optional = false)
    {
        reader.NotNull();
        name.NotNull();

        int ordinal;
        try
        {
            ordinal = reader.GetOrdinal(name);
        }
        catch (IndexOutOfRangeException ex)
        {
            if (optional)
            {
                return StatusCode.NotFound;
            }

            throw new IndexOutOfRangeException($"{name} is not in the SqlDataReader", ex);
        }

        return reader.Get<T>(ordinal);
    }

    /// <summary>
    /// Get value from SQL Data Reader by column ordinal
    /// </summary>
    /// <typeparam name="T">value type (supports nullable, enum, Guid, and IConvertible types)</typeparam>
    /// <param name="reader">SQL data reader</param>
    /// <param name="ordinal">zero-based column ordinal</param>
    /// <returns>converted value, or NotFound if the column is DBNull</returns>
    public static Option<T> Get<T>(this SqlDataReader reader, int ordinal)
    {
        reader.NotNull();

        if (reader.IsDBNull(ordinal))
        {
            return StatusCode.NotFound;
        }

        return new Option<T>(ConvertTool.ConvertTo<T>(reader.GetValue(ordinal)));
    }

    public static async Task<Option<TNew>> ExecuteSingle<T, TNew>(this SqlQuery query, Func<T, TNew> mapper) where T : class, new()
    {
        var list = await query.ExecuteSelect(mapper);
        if (list.IsError()) return list.ToOptionStatus<TNew>();

        Option<TNew> result = list.Return() switch
        {
            { Count: 0 } => StatusCode.NotFound,
            { Count: > 1 } => StatusCode.Conflict,
            var l => l.First(),
        };

        return result;
    }


    public static async Task<Option<IReadOnlyList<TNew>>> ExecuteSelect<T, TNew>(this SqlQuery query, Func<T, TNew> mapper) where T : class, new()
    {
        var list = await query.Execute<T>();
        if (list.IsError()) return list.ToOptionStatus<IReadOnlyList<TNew>>();

        var newList = new List<TNew>();

        foreach (T item in list.Return())
        {
            newList.Add(mapper(item));
        }

        return new Option<IReadOnlyList<TNew>>(newList, StatusCode.OK);
    }
}
