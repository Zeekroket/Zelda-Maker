using ZeldaMaker.Core;
using ZeldaMaker.GameBoy;

static void Check(string name, bool condition)
{
    if (!condition)
        throw new InvalidOperationException(name);
    Console.WriteLine("PASS " + name);
}

static bool Reject(Action action)
{
    try { action(); return false; }
    catch (ArgumentException) { return true; }
}

if (args.Length != 0)
    return args.Length != 2 ? 2 : args[0] switch
    {
        "--local-rom" => NativeReaderTests.LocalProbe(args[1]),
        "--local-inventory" => NativeModelTests.LocalProbe(args[1]),
        "--local-graphics" => LadxGraphicsTests.LocalProbe(args[1]),
        "--local-workflow" => LocalWorkflowProbe.Run(args[1]),
        "--local-tree-removal" => LocalWorkflowProbe.FindTreeRemoval(args[1]),
        _ => 2
    };

var room = LinkAwakeningDxProfile.DefaultEditorRoom;
var other = new RoomId("overworld", 0xA3, "primary");
var alternative = new RoomId("overworld", 0xA2, "alternate");
var id = new ProjectId(new Guid("00000000-0000-0000-0000-000000000001"));
var a = new PlacementId(new Guid("00000000-0000-0000-0000-000000000002"));
var b = new PlacementId(new Guid("00000000-0000-0000-0000-000000000003"));
var asset = new AssetId("synthetic:object");
var p = new Placement(a, asset, room, new Cell(1, 2));
var q = new Placement(b, asset, other, new Cell(3, 4));
var moved = new Placement(a, asset, room, new Cell(2, 2));
var replaced = new Placement(a, new AssetId("synthetic:replacement"), room, moved.Anchor);

var core = typeof(EditorSession).Assembly;
var adapter = typeof(LinkAwakeningDxProfile).Assembly;
Check("assembly-boundaries", core != adapter &&
    !core.GetReferencedAssemblies().Any(x => x.Name is "PresentationFramework" or "PresentationCore" or "WindowsBase" or "ZeldaMaker.GameBoy" or "ZeldaMaker") &&
    adapter.GetReferencedAssemblies().Any(x => x.Name == "ZeldaMaker.Core") &&
    !adapter.GetReferencedAssemblies().Any(x => x.Name is "PresentationFramework" or "PresentationCore" or "WindowsBase" or "ZeldaMaker"));
Check("profile-and-room-identity", LinkAwakeningDxProfile.Id == "ladx-us-v1.2" &&
    room == new RoomId("overworld", 0xA2, "primary") && room != alternative && room != other);
Check("invalid-identities", Reject(() => _ = new ProjectId(Guid.Empty)) &&
    Reject(() => _ = new PlacementId(Guid.Empty)) && Reject(() => _ = new AssetId(" ")) &&
    Reject(() => _ = new RoomId("overworld", -1, "primary")) &&
    Reject(() => _ = new Cell(-1, 0)));
var input = new List<Placement> { q };
var initial = new ProjectState(id, input);
input.Clear();
var readOnly = (IDictionary<PlacementId, Placement>)initial.Placements;
bool blocked;
try { readOnly.Clear(); blocked = false; }
catch (NotSupportedException) { blocked = true; }
Check("snapshot-ownership", blocked && initial.Placements.Count == 1 && initial.Placements[b] == q &&
    Reject(() => _ = new ProjectState(id, [q, q])));
var session = new EditorSession(initial, room);
Check("empty-history", !session.Undo() && !session.Redo() && !session.CanUndo && !session.CanRedo);
Check("place", session.Apply(new PlacementChange(a, null, p)) == EditResult.Applied &&
    session.State.Placements[a] == p && session.State.Placements[b] == q && session.State.Id == id);
Check("move", session.Apply(new PlacementChange(a, p, moved)) == EditResult.Applied &&
    session.State.Placements[a] == moved);
Check("replace", session.Apply(new PlacementChange(a, moved, replaced)) == EditResult.Applied &&
    session.State.Placements[a] == replaced);
Check("remove", session.Apply(new PlacementChange(a, replaced, null)) == EditResult.Applied &&
    !session.State.Placements.ContainsKey(a) && session.State.Placements[b] == q);
Check("undo-redo", session.Undo() && session.State.Placements[a] == replaced &&
    session.Redo() && !session.State.Placements.ContainsKey(a) && session.Undo());
var snapshot = session.State;
Check("navigation-preserves-state", session.CanRedo && session.CanUndo &&
    NavigateAndVerify(session, alternative, snapshot));
Check("noop-preserves-redo", session.Apply() == EditResult.EmptyOrNoChange &&
    session.Apply(new PlacementChange(a, replaced, replaced)) == EditResult.EmptyOrNoChange &&
    ReferenceEquals(snapshot, session.State) && session.CanRedo);
Check("stale-atomic-rejection", session.Apply(new PlacementChange(b, q, null),
    new PlacementChange(a, p, moved)) == EditResult.StaleState &&
    ReferenceEquals(snapshot, session.State) && session.CanRedo && session.State.Placements[b] == q);
Check("invalid-atomic-rejection", session.Apply(new PlacementChange(b, q, null),
    new PlacementChange(b, q, null)) == EditResult.InvalidChange &&
    session.Apply(new PlacementChange(a, replaced, q)) == EditResult.InvalidChange &&
    session.Apply(new PlacementChange(a, null, null)) == EditResult.InvalidChange &&
    ReferenceEquals(snapshot, session.State) && session.CanRedo);
Check("multi-record-command", session.Apply(new PlacementChange(a, replaced, moved),
    new PlacementChange(b, q, null)) == EditResult.Applied &&
    session.State.Placements.Count == 1 && session.State.Placements[a] == moved && !session.CanRedo);
var edited = session.State;
Check("atomic-undo-redo", session.Undo() && ReferenceEquals(snapshot, session.State) &&
    session.Redo() && ReferenceEquals(edited, session.State) && session.CurrentRoom == alternative);
Check("original-snapshot-preserved", initial.Placements.Count == 1 && initial.Placements[b] == q);
NativeReaderTests.Run(Check);
NativeModelTests.Run(Check);
CgbGraphicsTests.Run(Check);
LadxGraphicsTests.Run(Check);
NativeMacroTests.Run(Check);
NativeAlternateTests.Run(Check);
OverworldAssetCatalogTests.Run(Check);
OverworldNavigationTests.Run(Check);
WorkspaceProjectTests.Run(Check);
GraphicDraftEditorTests.Run(Check);
NativeFootprintEvidenceTests.Run(Check);
ProjectDocumentTests.Run(Check);
NativeRomBuildTests.Run(Check);
ExternalEmulatorTests.Run(Check);
return 0;

static bool NavigateAndVerify(EditorSession session, RoomId room, ProjectState expected)
{
    session.Navigate(room);
    return session.CurrentRoom == room && ReferenceEquals(session.State, expected) &&
        session.CanUndo && session.CanRedo;
}
