using System.Globalization;
using System.Text.RegularExpressions;
using Toolbox.Tools;

namespace Toolbox.Types;

/// <summary>
/// Provides property map value resolution for tokens in the form <c>{name}</c> or <c>{name:format}</c>.
/// </summary>
public static partial class PropertyMapResolver
{
    /// <summary>
    /// Replaces known property tokens, leaves unknown or incomplete tokens unchanged, and resolves <c>{{</c> to a
    /// literal opening brace.
    /// </summary>
    public static string Resolve<T>(this PropertyMap<T> propertyBag, string value, bool throwOnUnresolved = false)
    {
        propertyBag.NotNull();
        value.NotNull();

        return ResolverPattern().Replace(value, match =>
        {
            if (match.Value == "{{") return "{";

            if (!propertyBag.TryGetValue(match.Groups["name"].Value, out var property))
            {
                if (throwOnUnresolved) throw new InvalidOperationException($"Unresolved property: {match.Groups["name"].Value}");
                return match.Value;
            }

            var format = match.Groups["format"];
            return property switch
            {
                null => string.Empty,
                IFormattable formattable => formattable.ToString(format.Success ? format.Value : null, CultureInfo.InvariantCulture) ?? string.Empty,
                _ => Convert.ToString(property, CultureInfo.InvariantCulture) ?? string.Empty,
            };
        });
    }

    [GeneratedRegex(@"\{\{|\{(?<name>[^{}:]+)(?::(?<format>[^{}]*))?\}")]
    private static partial Regex ResolverPattern();
}
