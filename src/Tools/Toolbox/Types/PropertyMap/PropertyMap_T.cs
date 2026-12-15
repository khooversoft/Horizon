using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Toolbox.Tools;

namespace Toolbox.Types;

public interface IPropertyMap
{
    IEnumerable<KeyValuePair<string, object?>> Properties { get; }
}

public interface IPropertyMap<TValue> : IReadOnlyDictionary<string, TValue>, IPropertyMap
{
    new IEnumerable<KeyValuePair<string, TValue>> Properties { get; }
}

/// <summary>
/// Represents a thread-safe collection of named values that supports dictionary-style access and enumeration of
/// key/value pairs.
/// </summary>
/// <remarks>Uses a ConcurrentDictionary as the backing store. Key comparisons use the configured string
/// comparer.</remarks>
/// <typeparam name="T">The type of values stored in the property bag.</typeparam>
public class PropertyMap<T> : IEnumerable<KeyValuePair<string, T>>, IPropertyMap<T>
{
    private readonly ConcurrentDictionary<string, T> _properties;

    public PropertyMap(IEqualityComparer<string>? comparer = null) => _properties = new(comparer);

    public PropertyMap(IEnumerable<KeyValuePair<string, T>> properties, IEqualityComparer<string>? comparer = null)
    {
        properties.NotNull();
        _properties = new ConcurrentDictionary<string, T>(properties, comparer);
    }

    public T this[string key]
    {
        get => _properties.TryGetValue(key, out var value) ? value : throw new KeyNotFoundException($"The given key '{key}' was not present in the property map.");
        set => _properties[key] = value;
    }

    public int Count => _properties.Count;
    protected IEqualityComparer<string> KeyComparer => _properties.Comparer;

    public void Clear() => _properties.Clear();
    public PropertyMap<T> Clone() => new(this, _properties.Comparer);

    public T? AddOrUpdate(string key, Func<string, T> addValueFactory, Func<string, T, T> updateValueFactory) => _properties.AddOrUpdate(key, addValueFactory, updateValueFactory);
    public T? GetOrAdd(string key, Func<string, T> valueFactory) => _properties.GetOrAdd(key, valueFactory);
    public bool TryAdd(string key, T value) => _properties.TryAdd(key, value);

    public bool TryGetValue(string key, [MaybeNullWhen(false)] out T value) => _properties.TryGetValue(key, out value);
    public bool ContainsKey(string key) => _properties.ContainsKey(key);

    public bool Remove(string key) => _properties.Remove(key, out _);
    public bool TryRemove(string key, out T? value) => _properties.TryRemove(key, out value);

    public static PropertyMap<T> operator +(PropertyMap<T> bag, (string key, T value) subject)
    {
        bag[subject.key] = subject.value;
        return bag;
    }

    /// <summary>Adds or replaces the right bag's properties in the left bag and returns the left bag.</summary>
    /// <remarks>Each property is updated individually using the left bag's key comparer.</remarks>
    public static PropertyMap<T> operator +(PropertyMap<T> left, PropertyMap<T> right)
    {
        left.NotNull();
        right.NotNull();

        foreach (var property in right)
        {
            left[property.Key] = property.Value;
        }

        return left;
    }

    public IEnumerable<KeyValuePair<string, T>> Properties
    {
        get
        {
            foreach (var property in this)
            {
                yield return new KeyValuePair<string, T>(property.Key, property.Value);
            }
        }
    }

    IEnumerable<KeyValuePair<string, object?>> IPropertyMap.Properties
    {
        get
        {
            foreach (var property in this)
            {
                yield return new KeyValuePair<string, object?>(property.Key, property.Value);
            }
        }
    }

    public IEnumerable<string> Keys => _properties.Keys.ToArray();
    public IEnumerable<T> Values => _properties.Values.ToArray();
    public IEnumerator<KeyValuePair<string, T>> GetEnumerator() => ((IEnumerable<KeyValuePair<string, T>>)_properties).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)_properties).GetEnumerator();
}
