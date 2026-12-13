using System;
using System.Collections.Generic;
using System.Text;

namespace Toolbox.Types;

public static class OptionAsync
{
    public static async Task<Option<T>> ToSingleAsync<T>(this Task<IReadOnlyList<T>> result) => (await result) switch
    {
        { Count: 0 } => StatusCode.NotFound,
        { Count: 1 } v => v[0],
        _ => StatusCode.Conflict,
    };

    public static async Task<Option<T>> ToSingleAsync<T>(this Task<Option<IReadOnlyList<T>>> result) => (await result).ToSingle();

    public static async Task<Option<IReadOnlyList<T>>> ToOptionAsync<T>(this Task<IReadOnlyList<T>> result) => new Option<IReadOnlyList<T>>(await result);
}
