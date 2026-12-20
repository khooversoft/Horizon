using System.Linq.Expressions;
using System.Reflection;
using Toolbox.Data;
using Toolbox.Tools;

namespace Toolbox.Extensions;

public static class TypeExtensions
{
    public static string GetTypeName(this Type type)
    {
        return type switch
        {
            Type t when t.IsGenericType => t.Name + "_" + t.GetGenericArguments().Select(x => x.Name).Join("_"),
            _ => type.Name,
        };
    }

    public static string GetTypeName<T>(this T _) => typeof(T).GetTypeName();

    public static object? GetValue<T>(this T subject, string name)
    {
        ((object?)subject).NotNull();
        name.NotEmpty();

        return subject.GetType()
            .ListGetProperties()
            .FirstOrDefault(x => x.Name == name)
            .Assert(x => x is not null, _ => $"Property {name} not found on type {subject.GetType().Name}")!
            .GetValue(subject);
    }

    public static void SetValue<T>(this T subject, string name, object? value) where T : class
    {
        subject.NotNull();
        name.NotEmpty();

        subject.GetType()
            .ListSetProperties()
            .FirstOrDefault(x => x.Name == name)
            .Assert(x => x is not null, _ => $"Writable property {name} not found on type {subject.GetType().Name}")!
            .SetValue(subject, value);
    }

    public static IReadOnlyList<PropertyInfo> ListGetProperties(this Type subject)
    {
        subject.NotNull();

        return subject
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(x => x.CanRead && x.GetIndexParameters().Length == 0 && x.GetMethod?.IsPublic == true)
            .ToArray();
    }

    public static IReadOnlyList<PropertyInfo> ListSetProperties(this Type subject)
    {
        subject.NotNull();

        return subject
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(x => x.CanWrite && x.GetIndexParameters().Length == 0 && x.SetMethod?.IsPublic == true)
            .ToArray();
    }
}

public static class TypeTool<T>
{
    public static (string typeName, string propertyName) IdentityOf<TProperty>(Expression<Func<T, TProperty>> expression) => expression.Body switch
    {
        MemberExpression m => (typeof(T).FullName.NotEmpty(), m.Member.Name),
        _ => throw new ArgumentException("Expression must be a property access", nameof(expression)),
    };

    public static IReadOnlyList<PropertyInfo> ListGetProperties() => typeof(T)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(x => x.CanRead && x.GetIndexParameters().Length == 0 && x.GetMethod?.IsPublic == true)
            .ToArray();

    public static IReadOnlyList<PropertyInfo> ListSetProperties() => typeof(T)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(x => x.CanWrite && x.GetIndexParameters().Length == 0 && x.SetMethod?.IsPublic == true)
            .ToArray();
}
