using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Toolbox.Tools;

public static class ConvertTool
{
    public static T ConvertTo<T>(object value)
    {
        if (value is T typed) return typed;

        // Nullable<X> is converted as X; boxed X unboxes to Nullable<X>
        Type targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

        object result = targetType switch
        {
            Type t when t == typeof(string) => System.Convert.ToString(value, CultureInfo.InvariantCulture)!,
            Type t when t.IsEnum => value is string s ? Enum.Parse(t, s, ignoreCase: true) : Enum.ToObject(t, value),
            Type t when t == typeof(Guid) => value switch
            {
                Guid g => g,
                byte[] bytes => new Guid(bytes),
                _ => Guid.Parse(System.Convert.ToString(value, CultureInfo.InvariantCulture)!),
            },
            Type t => System.Convert.ChangeType(value, t, CultureInfo.InvariantCulture),
        };

        return (T)result;
    }
}
