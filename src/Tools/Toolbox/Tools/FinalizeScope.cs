namespace Toolbox.Tools;

/// <summary>
/// Runs <c>finalizeAction</c> on <see cref="Dispose"/>, or <c>cancelAction</c> (if provided) on <see cref="Cancel"/>.
/// Exactly one of the actions runs, at most once, even when called concurrently.
/// </summary>
public sealed class FinalizeScope : IDisposable
{
    private Actions? _actions;

    public FinalizeScope(Action finalizeAction) => _actions = new Actions(finalizeAction.NotNull(), null);

    public FinalizeScope(Action finalizeAction, Action cancelAction) =>
        _actions = new Actions(finalizeAction.NotNull(), cancelAction.NotNull());

    /// <summary>True when the scope has been disposed or cancelled.</summary>
    public bool IsCompleted => Volatile.Read(ref _actions) is null;

    /// <summary>Suppresses the finalize action and runs the cancel action, if any.</summary>
    public void Cancel() => Interlocked.Exchange(ref _actions, null)?.CancelAction?.Invoke();

    public void Dispose() => Interlocked.Exchange(ref _actions, null)?.FinalizeAction.Invoke();

    private sealed record Actions(Action FinalizeAction, Action? CancelAction);
}

/// <summary>
/// Runs <c>finalizeAction</c> on <see cref="Dispose"/>, or <c>cancelAction</c> (if provided) on <see cref="Cancel"/>,
/// passing the scope's value. Exactly one of the actions runs, at most once, even when called concurrently.
/// </summary>
public sealed class FinalizeScope<T> : IDisposable
{
    private Actions? _actions;

    public FinalizeScope(T value, Action<T> finalizeAction)
    {
        Value = value;
        _actions = new Actions(finalizeAction.NotNull(), null);
    }

    public FinalizeScope(T value, Action<T> finalizeAction, Action<T> cancelAction)
    {
        Value = value;
        _actions = new Actions(finalizeAction.NotNull(), cancelAction.NotNull());
    }

    public T Value { get; }

    /// <summary>True when the scope has been disposed or cancelled.</summary>
    public bool IsCompleted => Volatile.Read(ref _actions) is null;

    /// <summary>Suppresses the finalize action and runs the cancel action, if any.</summary>
    public void Cancel() => Interlocked.Exchange(ref _actions, null)?.CancelAction?.Invoke(Value);

    public void Dispose() => Interlocked.Exchange(ref _actions, null)?.FinalizeAction.Invoke(Value);

    public static implicit operator T(FinalizeScope<T> scope) => scope.NotNull().Value;

    private sealed record Actions(Action<T> FinalizeAction, Action<T>? CancelAction);
}
