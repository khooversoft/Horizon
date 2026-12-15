using System.Diagnostics.CodeAnalysis;
using Toolbox.Tools;

namespace Toolbox.Types;

/// <summary>
/// Represents a property bag that stores values as <see langword="object"/> instances keyed by property name.
/// </summary>
/// <remarks>Provides a non-generic wrapper over <see cref="PropertyMap{TValue}"/> using <see langword="object"/>
/// values, with optional key comparison behavior supplied through an <see cref="IEqualityComparer{T}"/>.</remarks>
public class PropertyMap : PropertyMap<object?>
{
    public PropertyMap(IEqualityComparer<string>? comparer = null) : base(comparer)
    {
    }

    public PropertyMap(IEnumerable<KeyValuePair<string, object?>> properties, IEqualityComparer<string>? comparer = null)
        : base(properties, comparer)
    {
    }

    public PropertyMap Add<T>(T value) where T : notnull
    {
        this[value.GetType().Name] = value;
        return this;
    }

    public PropertyMap Add<T>(string key, T value) where T : notnull
    {
        this[key] = value;
        return this;
    }

    public PropertyMap AddRange<T>(params IEnumerable<T> properties) where T : notnull
    {
        foreach (var property in properties) Add(property);
        return this;
    }

    public new PropertyMap Clone() => new(this, KeyComparer);

    public T Get<T>() where T : notnull
    {
        if (TryGetValue(typeof(T).Name, out var obj) && obj is T typedValue) return typedValue;
        throw new KeyNotFoundException($"PropertyBag does not contain a value of type '{typeof(T).Name}'");
    }

    public T Get<T>(string key) where T : notnull
    {
        if (TryGetValue(key, out var obj) && obj is T typedValue) return typedValue;
        throw new KeyNotFoundException($"PropertyBag does not contain a value of type '{typeof(T).Name}'");
    }

    public bool TryGetValue<T>([MaybeNullWhen(false)] out T value) where T : notnull
    {
        if (TryGetValue(typeof(T).Name, out var obj) && obj is T typedValue)
        {
            value = typedValue;
            return true;
        }

        value = default;
        return false;
    }

    public bool HasValue(string name) => TryGetValue(name, out var subject) && subject is not null;

    public object? Verify<T>()
    {
        (TryGetValue(typeof(T).Name, out var subject) && subject is T).BeTrue($"{typeof(T).Name} is required");
        return subject;
    }

    public object? Verify<T>(Func<T, bool> verify)
    {
        (TryGetValue(typeof(T).Name, out var subject) && subject is T typedValue && verify(typedValue)).BeTrue($"{typeof(T).Name} is failed to verify");
        return subject;
    }

    public object? Verify<T>(string name, Func<T, bool> verify)
    {
        (TryGetValue(name, out var subject) && subject is T typedValue && verify(typedValue)).BeTrue($"{name} is failed to verify");
        return subject;
    }

    public object? Verify(string name, Func<object?, bool> verify)
    {
        (TryGetValue(name, out var subject) && verify(subject)).BeTrue();
        return subject;
    }

    ///Adds a key-value pair to a property map.The property map to update.The key and value pair to add.The updated property map.
    public static PropertyMap operator +(PropertyMap bag, (string key, object? value) subject)
    {
        bag[subject.key] = subject.value;
        return bag;
    }

    /// <summary>Adds or replaces the right bag's properties in the left bag and returns the left bag.</summary>
    public static PropertyMap operator +(PropertyMap left, PropertyMap right)
    {
        left.NotNull();
        right.NotNull();

        foreach (var property in right) left[property.Key] = property.Value;
        return left;
    }

    /// <summary>Adds or replaces the typed right bag's properties in the left bag and returns the left bag.</summary>
    public static PropertyMap operator +(PropertyMap left, IPropertyMap right)
    {
        left.NotNull();
        right.NotNull();

        foreach (var property in right.Properties) left[property.Key] = property.Value;
        return left;
    }
}
