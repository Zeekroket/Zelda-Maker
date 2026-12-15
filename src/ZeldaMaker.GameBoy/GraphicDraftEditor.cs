using ZeldaMaker.Core;

namespace ZeldaMaker.GameBoy;

// In-memory graphic design changes, not native placement authorization.
// All mutations use the existing project-owned reversible editor commands.
public sealed record DraftAppearance(IReadOnlyList<FootprintCell> Cells,CgbFrame Frame);
public sealed record DraftOperation(EditResult Result,string Message);

public sealed class GraphicDraftEditor
{
    private readonly EditorSession session;
    private readonly Func<AssetId,RoomId,int,Cell,DraftAppearance?> resolve;

    public GraphicDraftEditor(EditorSession session,Func<AssetId,RoomId,int,Cell,DraftAppearance?> resolve)
    {
        this.session=session??throw new ArgumentNullException(nameof(session));
        this.resolve=resolve??throw new ArgumentNullException(nameof(resolve));
    }

    private IEnumerable<Placement> InRoom(RoomId room) =>
        session.State.Placements.Values.Where(p=>p.Room==room);

    private DraftAppearance? Appearance(AssetId asset,RoomId room,int page,Cell anchor)
    {
        var value=resolve(asset,room,page,anchor);
        if(value is null || value.Cells.Count==0 || value.Cells.Distinct().Count()!=value.Cells.Count)
            return null;
        int width=checked((value.Cells.Max(c=>c.X)-value.Cells.Min(c=>c.X)+1)*16);
        int height=checked((value.Cells.Max(c=>c.Y)-value.Cells.Min(c=>c.Y)+1)*16);
        return value.Frame.Width==width && value.Frame.Height==height?value:null;
    }

    private static HashSet<(int X,int Y)> Occupied(DraftAppearance appearance,Cell anchor) =>
        appearance.Cells.Select(c=>(anchor.X+c.X,anchor.Y+c.Y)).ToHashSet();

    public Placement? Hit(RoomId room,Cell cell,int page)
    {
        foreach(var placement in InRoom(room))
        {
            var appearance=Appearance(placement.Asset,room,page,placement.Anchor);
            if(appearance is not null && Occupied(appearance,placement.Anchor).Contains((cell.X,cell.Y)))
                return placement;
        }
        return null;
    }

    private static DraftOperation Block(string why) => new(EditResult.InvalidChange,why);

    private DraftOperation Change(Placement? previous,Placement? next)
    {
        var result=session.Apply(new PlacementChange((previous??next)!.Id,previous,next));
        return new(result,result==EditResult.Applied?"Visual draft updated; native placement is unqualified.":
            result==EditResult.EmptyOrNoChange?"No change.":"Draft command rejected.");
    }

    // The preview and commit use the same geometric/overlap checks.
    private (string? Error,Placement? Replacement) AssessPlace(RoomId room,AssetId asset,Cell anchor,int page)
    {
        var appearance=Appearance(asset,room,page,anchor);
        if(appearance is null) return ("No resolved graphic candidate in this room.",null);
        if(!AssetFootprint.Fits(appearance.Cells,anchor)) return ("Footprint extends outside the room.",null);
        var occupied=Occupied(appearance,anchor);
        Placement? replacement=null;
        foreach(var existing in InRoom(room))
        {
            var other=Appearance(existing.Asset,room,page,existing.Anchor);
            if(other is null) return ("Existing draft appearance is unresolved.",null);
            var otherCells=Occupied(other,existing.Anchor);
            if(!occupied.Overlaps(otherCells)) continue;
            if(replacement is not null || !occupied.SetEquals(otherCells))
                return ("Would overlap an existing draft footprint; move or remove it first.",null);
            replacement=existing;
        }
        return (null,replacement);
    }

    public string? PlaceError(RoomId room,AssetId asset,Cell anchor,int page) =>
        AssessPlace(room,asset,anchor,page).Error;

    public DraftOperation Place(RoomId room,AssetId asset,Cell anchor,int page)
    {
        var (error,replacement)=AssessPlace(room,asset,anchor,page);
        if(error is not null) return Block(error);
        var id=replacement?.Id??new PlacementId(Guid.NewGuid());
        return Change(replacement,new Placement(id,asset,room,anchor));
    }

    public static bool TryDragAnchor(Cell originalAnchor,Cell grabbed,Cell target,out Cell anchor)
    {
        long x=(long)originalAnchor.X+target.X-grabbed.X;
        long y=(long)originalAnchor.Y+target.Y-grabbed.Y;
        anchor=originalAnchor;
        if(x<0||x>=10||y<0||y>=8) return false;
        anchor=new Cell((int)x,(int)y);
        return true;
    }

    public string? MoveError(RoomId room,PlacementId id,Cell anchor,int page)
    {
        if(!session.State.Placements.TryGetValue(id,out var previous)||previous.Room!=room)
            return "Select an existing draft placement.";
        if(previous.Asset==NativeTreePlacement.RemovalAsset)
            return "A removal refers to its original tree and cannot be moved.";
        var appearance=Appearance(previous.Asset,room,page,anchor);
        if(appearance is null || !AssetFootprint.Fits(appearance.Cells,anchor))
            return "Unresolved or outside-room footprint.";
        var occupied=Occupied(appearance,anchor);
        foreach(var existing in InRoom(room).Where(p=>p.Id!=id))
        {
            var other=Appearance(existing.Asset,room,page,existing.Anchor);
            if(other is null || occupied.Overlaps(Occupied(other,existing.Anchor)))
                return "Would overlap another draft placement.";
        }
        return null;
    }

    public DraftOperation Move(RoomId room,PlacementId id,Cell anchor,int page)
    {
        var error=MoveError(room,id,anchor,page);
        if(error is not null) return Block(error);
        var previous=session.State.Placements[id];
        return Change(previous,new Placement(id,previous.Asset,room,anchor));
    }

    public DraftOperation Remove(RoomId room,PlacementId id)
    {
        if(!session.State.Placements.TryGetValue(id,out var previous)||previous.Room!=room)
            return Block("Only a draft placement can be removed; original room remains intact.");
        return Change(previous,null);
    }

    // Validate every imported placement against all supported explicit pages
    // and reject conflicting footprints before publishing a restored session.
    public void ValidateRestoredState()
    {
        foreach(var group in session.State.Placements.Values.GroupBy(p=>p.Room))
            foreach(int page in new[]{0,0x40,0x80,0xC0})
            {
                var occupied=new HashSet<(int X,int Y)>();
                foreach(var placement in group)
                {
                    var appearance=Appearance(placement.Asset,placement.Room,page,placement.Anchor);
                    if(appearance is null||!AssetFootprint.Fits(appearance.Cells,placement.Anchor))
                        throw new InvalidDataException("A saved draft placement has an unresolved or invalid graphic footprint.");
                    foreach(var cell in Occupied(appearance,placement.Anchor))
                        if(!occupied.Add(cell)) throw new InvalidDataException("Saved draft footprints overlap.");
                }
            }
    }

    public CgbFrame Compose(RoomId room,CgbFrame original,int page)
    {
        if(original.Width!=160||original.Height!=128) throw new ArgumentException("Expected standard room.");
        var pixels=original.Pixels.ToArray();
        foreach(var placement in InRoom(room))
        {
            var appearance=Appearance(placement.Asset,room,page,placement.Anchor)
                ??throw new InvalidOperationException("Draft appearance is unresolved.");
            if(!AssetFootprint.Fits(appearance.Cells,placement.Anchor))
                throw new InvalidOperationException("Draft footprint outside room.");
            int left=appearance.Cells.Min(c=>c.X),top=appearance.Cells.Min(c=>c.Y);
            foreach(var cell in appearance.Cells)
                for(int y=0;y<16;y++)
                    for(int x=0;x<16;x++)
                    {
                        var pixel=appearance.Frame.At((cell.X-left)*16+x,(cell.Y-top)*16+y);
                        if(!pixel.Transparent)
                            pixels[((placement.Anchor.Y+cell.Y)*16+y)*160+(placement.Anchor.X+cell.X)*16+x]=pixel;
                    }
        }
        return new CgbFrame(160,128,pixels);
    }
}
