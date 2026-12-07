namespace ZeldaMaker.Core;

// An in-memory project lifecycle. Persistence, filesystem identity and
// recovery are deliberately separate from this logical session.
public sealed class WorkspaceProject
{
    private ProjectState baseline;
    public string Name { get; }
    public string SourceIdentity { get; }
    public EditorSession Session { get; }
    public bool HasEdits => !SamePlacements(baseline,Session.State);

    public WorkspaceProject(string name,string sourceIdentity,ProjectState initial,RoomId room)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceIdentity);
        Name=name.Trim();
        SourceIdentity=sourceIdentity;
        baseline=initial ?? throw new ArgumentNullException(nameof(initial));
        Session=new EditorSession(initial,room);
    }

    // Called only after the storage transaction verifies the exact snapshot.
    public void MarkSaved() => baseline=Session.State;

    private static bool SamePlacements(ProjectState a,ProjectState b) =>
        a.Id==b.Id && a.Placements.Count==b.Placements.Count &&
        a.Placements.All(pair=>b.Placements.TryGetValue(pair.Key,out var value)&&value==pair.Value);
}
