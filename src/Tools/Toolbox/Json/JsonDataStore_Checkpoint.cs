using System.Text.Json.Nodes;

namespace Toolbox.Tools;

/// <summary>
/// Checkpoint support: a checkpoint pushes a snapshot (deep copy) of the current tree onto a stack so that later
/// changes can be rolled back (<see cref="Restore"/>) or kept (<see cref="Commit"/>). Checkpoints nest; restoring or
/// committing to a specific id also discards every checkpoint created after it.
///
/// Typical usage...
///
///   using (var checkpoint = store.Checkpoint())
///   {
///       store.SetValue(...);
///       if (ok) store.Commit(checkpoint);    // keep changes; otherwise dispose rolls back
///   }
/// </summary>
public partial class JsonDataStore
{
    private readonly Stack<CheckpointMarker> _checkpoints = new();

    /// <summary>Number of active (not yet committed or restored) checkpoints.</summary>
    public int CheckpointCount
    {
        get { lock (_lock) return _checkpoints.Count; }
    }

    /// <summary>Returns true if a checkpoint with the id is active.</summary>
    public bool HasCheckpoint(string id)
    {
        id.NotEmpty();
        lock (_lock) return FindCheckpoint(id) >= 0;
    }

    /// <summary>
    /// Saves a snapshot of the current tree. The returned scope holds the checkpoint id (implicitly converts to string).
    /// Disposing the scope restores the checkpoint if it is still active; <see cref="FinalizeScope{T}.Cancel"/> commits it.
    /// </summary>
    /// <param name="id">Optional unique id, used to restore or commit to this checkpoint; a new id is generated if null.</param>
    public FinalizeScope<string> Checkpoint(string? id = null)
    {
        string checkpointId = id ?? Guid.NewGuid().ToString();
        checkpointId.NotEmpty();

        lock (_lock)
        {
            FindCheckpoint(checkpointId).Assert(x => x < 0, $"Checkpoint already exists, id={checkpointId}");
            _checkpoints.Push(new CheckpointMarker(checkpointId, _root.DeepClone()));
        }

        return new FinalizeScope<string>(checkpointId, x => TryUnwind(x, restore: true), x => TryUnwind(x, restore: false));
    }

    /// <summary>
    /// Rolls the tree back to the snapshot of the most recent checkpoint, or of the checkpoint with <paramref name="id"/>
    /// (discarding all checkpoints created after it). Throws if the checkpoint does not exist.
    /// </summary>
    public void Restore(string? id = null)
    {
        lock (_lock) Unwind(id, restore: true);
    }

    /// <summary>
    /// Keeps the current tree and removes the most recent checkpoint, or the checkpoint with <paramref name="id"/>
    /// (including all checkpoints created after it). Throws if the checkpoint does not exist.
    /// </summary>
    public void Commit(string? id = null)
    {
        lock (_lock) Unwind(id, restore: false);
    }

    private void Unwind(string? id, bool restore)
    {
        string action = restore ? "restore" : "commit";
        _checkpoints.Count.Assert(x => x > 0, $"Cannot {action}, no checkpoints exist");

        if (id is not null)
        {
            FindCheckpoint(id).Assert(x => x >= 0, $"Cannot {action}, checkpoint not found, id={id}");
        }

        CheckpointMarker marker;
        do
        {
            marker = _checkpoints.Pop();
        }
        while (id is not null && marker.Id != id);

        if (restore) _root = marker.Root;
    }

    private void TryUnwind(string id, bool restore)
    {
        lock (_lock)
        {
            // Checkpoint may have already been committed or restored explicitly (directly or by an outer checkpoint)
            if (FindCheckpoint(id) < 0) return;
            Unwind(id, restore);
        }
    }

    // Returns the stack depth position (0 = top) of the checkpoint, or -1 if not found
    private int FindCheckpoint(string id)
    {
        int index = 0;
        foreach (CheckpointMarker marker in _checkpoints)
        {
            if (marker.Id == id) return index;
            index++;
        }

        return -1;
    }

    private sealed record CheckpointMarker(string Id, JsonNode Root);
}
