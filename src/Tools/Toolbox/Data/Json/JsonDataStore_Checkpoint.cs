using System.Text.Json.Nodes;
using Toolbox.Tools;

namespace Toolbox.Data;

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
        lock (_lock) return FindCheckpoint(id) is not null;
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
        CheckpointMarker marker;

        lock (_lock)
        {
            (FindCheckpoint(checkpointId) is null).Assert(x => x, $"Checkpoint already exists, id={checkpointId}");
            marker = new CheckpointMarker(checkpointId, _root.DeepClone());
            _checkpoints.Push(marker);
        }

        // Bind the scope to its own marker, not the id, so a stale scope never unwinds a newer checkpoint reusing the id
        return new FinalizeScope<string>(checkpointId, _ => TryUnwind(marker, restore: true), _ => TryUnwind(marker, restore: false));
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

        CheckpointMarker target = id is null
            ? _checkpoints.Peek()
            : FindCheckpoint(id) ?? throw new ArgumentException($"Cannot {action}, checkpoint not found, id={id}");

        UnwindTo(target, restore);
    }

    private void UnwindTo(CheckpointMarker target, bool restore)
    {
        while (!ReferenceEquals(_checkpoints.Pop(), target)) { }

        if (restore) _root = target.Root;
    }

    private void TryUnwind(CheckpointMarker marker, bool restore)
    {
        lock (_lock)
        {
            // Checkpoint may have already been committed or restored explicitly (directly, by an outer checkpoint, or by Load)
            if (!_checkpoints.Any(x => ReferenceEquals(x, marker))) return;
            UnwindTo(marker, restore);
        }
    }

    private CheckpointMarker? FindCheckpoint(string id) => _checkpoints.FirstOrDefault(x => x.Id == id);

    // Class (not record) so markers are compared by reference identity
    private sealed class CheckpointMarker(string id, JsonNode root)
    {
        public string Id { get; } = id;
        public JsonNode Root { get; } = root;
    }
}
