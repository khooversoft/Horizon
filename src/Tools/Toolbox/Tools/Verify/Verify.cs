using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;

using Toolbox.Extensions;

namespace Toolbox.Tools;

public static class Verify
{
    /// <summary>
    /// Verify action throws <typeparamref name="TException"/> or a derived exception
    /// </summary>
    public static void Throws<TException>(Action action, string? because = null) where TException : Exception
    {
        action.NotNull();

        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(UnexpectedException<TException>(ex, because), ex);
        }

        throw new ArgumentException(Verify.FormatException($"Should throw ex={typeof(TException).Name}", because));
    }

    /// <summary>
    /// Verify async action throws <typeparamref name="TException"/> or a derived exception
    /// </summary>
    public static async Task ThrowsAsync<TException>(Func<Task> action, string? because = null) where TException : Exception
    {
        action.NotNull();

        try
        {
            await action();
        }
        catch (TException)
        {
            return;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(UnexpectedException<TException>(ex, because), ex);
        }

        throw new ArgumentException(Verify.FormatException($"Should throw ex={typeof(TException).Name}", because));
    }

    /// <summary>
    /// Verify subject is not null or default
    /// </summary>
    /// <typeparam name="T">subject type</typeparam>
    /// <param name="subject">subject</param>
    /// <param name="message">optional exception message</param>
    /// <param name="name">name of subject</param>
    /// <returns>subject</returns>
    [DebuggerStepThrough]
    [return: NotNull]
    public static T NotNull<T>([NotNull] this T subject, string? message = null, [CallerArgumentExpression("subject")] string name = "")
    {
        if (subject != null && !EqualityComparer<T>.Default.Equals(subject, default!)) return subject;
        throw new ArgumentNullException(name, message ?? $"{name} is Null");
    }

    /// <summary>
    /// Verify subject is null
    /// </summary>
    /// <typeparam name="T">subject type</typeparam>
    /// <param name="subject">subject</param>
    /// <param name="message">optional exception message</param>
    /// <param name="name">name of subject</param>
    /// <returns>subject</returns>
    [DebuggerStepThrough]
    public static T BeNull<T>(this T subject, string? message = null, [CallerArgumentExpression("subject")] string name = "")
    {
        if (subject is null) return subject;
        throw new ArgumentException(message ?? $"{name} not Null", name);
    }

    /// <summary>
    /// Verify subject is not null, empty, or whitespace
    /// </summary>
    /// <param name="subject">subject</param>
    /// <param name="message">optional exception message</param>
    /// <param name="name">name of subject</param>
    /// <returns>subject</returns>
    [DebuggerStepThrough]
    [return: NotNull]
    public static string NotEmpty([NotNull] this string? subject, string? message = null, [CallerArgumentExpression("subject")] string name = "")
    {
        if (subject.IsNotEmpty()) return subject;
        throw new ArgumentNullException(name, message ?? $"{name} is Empty or null");
    }

    private static string UnexpectedException<TException>(Exception ex, string? because) where TException : Exception =>
        FormatException($"Expected ex={typeof(TException).Name}, actual ex={ex.GetType().Name}, message={ex.Message}", because);

    [DebuggerStepThrough]
    internal static string FormatException(string message, string? because = null)
    {
        var sb = new StringBuilder(message.NotEmpty());

        if (because.IsNotEmpty())
        {
            sb.Append(", because=");
            sb.Append(because);
        }

        return sb.ToString();
    }
}
