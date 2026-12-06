namespace ZeldaMaker.Core;

public sealed record PlacementChange(PlacementId Id, Placement? Before, Placement? After);

public enum EditResult
{
    Applied,
    EmptyOrNoChange,
    InvalidChange,
    StaleState
}

// Single editor-thread owner. All logical changes in a command are checked
// against the same immutable snapshot before a new snapshot is published.
public sealed class EditorSession
{
    private readonly Stack<ProjectState> undo = new();
    private readonly Stack<ProjectState> redo = new();

    public ProjectState State { get; private set; }
    public RoomId CurrentRoom { get; private set; }
    public bool CanUndo => undo.Count != 0;
    public bool CanRedo => redo.Count != 0;

    public EditorSession(ProjectState initial, RoomId room)
    {
        State = initial ?? throw new ArgumentNullException(nameof(initial));
        CurrentRoom = room ?? throw new ArgumentNullException(nameof(room));
    }

    public void Navigate(RoomId room) =>
        CurrentRoom = room ?? throw new ArgumentNullException(nameof(room));

    public EditResult Apply(params PlacementChange[] changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        var seen = new HashSet<PlacementId>();
        var next = new Dictionary<PlacementId, Placement>(State.Placements);
        bool changed = false;
        foreach (var change in changes)
        {
            if (change is null || change.Id is null || !seen.Add(change.Id) ||
                (change.Before is not null && change.Before.Id != change.Id) ||
                (change.After is not null && change.After.Id != change.Id) ||
                (change.Before is null && change.After is null))
                return EditResult.InvalidChange;

            State.Placements.TryGetValue(change.Id, out var actual);
            if (actual != change.Before)
                return EditResult.StaleState;
            if (actual == change.After)
                continue;
            if (change.After is null)
                next.Remove(change.Id);
            else
                next[change.Id] = change.After;
            changed = true;
        }

        if (!changed)
            return EditResult.EmptyOrNoChange;
        var candidate = new ProjectState(State.Id, next.Values);
        undo.Push(State);
        State = candidate;
        redo.Clear();
        return EditResult.Applied;
    }

    public bool Undo()
    {
        if (!undo.TryPeek(out var previous))
            return false;
        redo.Push(State);
        State = previous;
        undo.Pop();
        return true;
    }

    public bool Redo()
    {
        if (!redo.TryPeek(out var next))
            return false;
        undo.Push(State);
        State = next;
        redo.Pop();
        return true;
    }
}
