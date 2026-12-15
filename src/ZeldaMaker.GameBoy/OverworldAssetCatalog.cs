using ZeldaMaker.Core;

namespace ZeldaMaker.GameBoy;

public enum OverworldAssetKind { OverlayTile, NativeObject, Macro }
public enum OverworldAssetCategory { Terrain, Objects, Buildings, Unclassified }

public sealed record AssetRoomContext(int Slot, bool Alternate);
public sealed record OverworldAssetDefinition(AssetId Id, string Name,
    OverworldAssetKind Kind, OverworldAssetCategory Category, byte NativeId,
    IReadOnlyList<AssetRoomContext> ObservedContexts, NativeOverworldMacro? Macro,
    string PlacementLimitation, IReadOnlyList<AssetRoomContext>? MatchingOverlayContexts = null)
{
    public bool ObservedIn(AssetRoomContext room) => ObservedContexts.Contains(room);
}

public sealed record OverworldAssetPreview(CgbFrame? Frame, string Explanation);

// A catalog identity is distinct from an individual placement or appearance.
// Observed native object commands are not automatically equivalent to overlay
// metatiles with the same numeric ID.
public sealed class OverworldAssetCatalog
{
    private readonly LadxOverworldRenderer renderer;
    public const int SchemaVersion = 1;
    public string Profile => renderer.Inventory.Profile;
    public IReadOnlyList<OverworldAssetDefinition> Assets { get; }

    public OverworldAssetCatalog(LadxOverworldRenderer renderer)
    {
        this.renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
        Assets = Build(renderer.Inventory.Overworld, renderer.AlternateRooms,
            renderer.Inventory.Objects, renderer.Macros);
    }

    public static IReadOnlyList<OverworldAssetDefinition> Build(
        IReadOnlyList<NativeOverworld> rooms, IReadOnlyList<NativeAlternateOverworld> alternates,
        IReadOnlyList<NativeObjectBinding> objects, IReadOnlyList<NativeOverworldMacro> macros)
    {
        var entries = new List<OverworldAssetDefinition>();
        var tiles = rooms.SelectMany(r => r.Overlay.Select(id => (Id:id, Room:new AssetRoomContext(r.Slot,false))))
            .Concat(alternates.SelectMany(a => a.Room.Overlay.Select(id =>
                (Id:id,Room:new AssetRoomContext(a.Room.Slot,true)))));
        foreach (var group in tiles.GroupBy(x=>x.Id).OrderBy(g=>g.Key))
        {
            var (name,category) = TileLabel(group.Key);
            entries.Add(new(new AssetId($"ladx-us-v1.2/overworld/overlay/{group.Key:X2}"),
                name,OverworldAssetKind.OverlayTile,category,group.Key,
                Contexts(group.Select(x=>x.Room)),null,
                "Graphic cell only; native placement and collision rules require reconciliation."));
        }
        var overlaysByRoom = rooms.ToDictionary(x=>new AssetRoomContext(x.Slot,false),x=>x.Overlay);
        foreach (var alternate in alternates)
            overlaysByRoom.Add(new(alternate.Room.Slot,true),alternate.Room.Overlay);
        foreach (var group in objects.Where(x=>x.Id.Group==NativeRoomGroup.Overworld)
            .GroupBy(x=>x.Id.Value).OrderBy(g=>g.Key))
        {
            var macro = macros.SingleOrDefault(x=>x.Id==group.Key);
            var matches = macro is null ? Contexts(group.Where(binding =>
            {
                var room = new AssetRoomContext(binding.Key.Slot,binding.Key.Variant!="primary");
                return overlaysByRoom.TryGetValue(room,out var overlay) &&
                    MatchesAuthoredOverlay(binding.Command,group.Key,overlay);
            }).Select(binding=>new AssetRoomContext(binding.Key.Slot,binding.Key.Variant!="primary"))) :
                Array.Empty<AssetRoomContext>();
            var (tileName,tileCategory)=TileLabel(group.Key);
            var (name,category) = macro is not null ? MacroLabel(group.Key) :
                matches.Count!=0 && tileCategory!=OverworldAssetCategory.Unclassified
                    ? (tileName,tileCategory)
                    : ($"Unclassified object {group.Key:X2}",OverworldAssetCategory.Unclassified);
            var kind = macro is null ? OverworldAssetKind.NativeObject : OverworldAssetKind.Macro;
            entries.Add(new(new AssetId($"ladx-us-v1.2/overworld/{(macro is null ? "object" : "macro")}/{group.Key:X2}"),
                name,kind,category,group.Key,Contexts(group.Select(x=>new AssetRoomContext(
                    x.Key.Slot,x.Key.Variant!="primary"))),macro,
                macro is null ? (matches.Count == 0
                    ? "Native command appearance and placement binding not yet reconciled."
                    : "Authored overlay match in observed contexts; native ownership, collision and placement not yet verified.") :
                    "Native graphic footprint; collision, boundaries, dependencies and placement not yet verified.",matches));
        }
        // Keep a definition even if it is not observed in the supplied room streams.
        foreach (var macro in macros.Where(m=>!entries.Any(e=>e.Kind==OverworldAssetKind.Macro&&e.NativeId==m.Id)))
        {
            var (name,category)=MacroLabel(macro.Id);
            entries.Add(new(new AssetId($"ladx-us-v1.2/overworld/macro/{macro.Id:X2}"),name,
                OverworldAssetKind.Macro,category,macro.Id,Array.Empty<AssetRoomContext>(),macro,
                "Native definition not observed in these streams; placement not verified."));
        }
        return entries.OrderBy(x=>x.Category).ThenBy(x=>x.Name,StringComparer.Ordinal)
            .ThenBy(x=>x.Id.Value,StringComparer.Ordinal).ToList().AsReadOnly();
    }

    // Compare authored native command coordinates with the independent
    // authored overlay. A match is a graphic observation, not proof of
    // runtime ownership, placement validity, or equivalence in another room.
    public static bool MatchesAuthoredOverlay(NativeCommand command,byte id,IReadOnlyList<byte> overlay)
    {
        if(overlay.Count!=80 || command.Kind==NativeCommandKind.Warp) return false;
        int position=command.Kind==NativeCommandKind.Object?command.Opcode:command.Operand1;
        int count=command.Kind==NativeCommandKind.Object?1:command.Opcode&15;
        if(count==0) return false;
        for(int i=0;i<count;i++)
        {
            int x=(position&15)+(command.Kind==NativeCommandKind.HorizontalRun?i:0);
            int y=(position>>4)+(command.Kind==NativeCommandKind.VerticalRun?i:0);
            if(x>=10||y>=8||overlay[y*10+x]!=id) return false;
        }
        return true;
    }

    private static IReadOnlyList<AssetRoomContext> Contexts(IEnumerable<AssetRoomContext> values) =>
        values.Distinct().OrderBy(x=>x.Slot).ThenBy(x=>x.Alternate).ToList().AsReadOnly();

    public static IReadOnlyList<OverworldAssetDefinition> Filter(IEnumerable<OverworldAssetDefinition> assets,
        string? query, OverworldAssetCategory? category, AssetRoomContext? observedRoom)
    {
        string term = query?.Trim() ?? "";
        return assets.Where(a=>(category is null || a.Category==category) &&
            (observedRoom is null || a.ObservedIn(observedRoom)) &&
            (term.Length==0 || a.Name.Contains(term,StringComparison.OrdinalIgnoreCase) ||
                a.Id.Value.Contains(term,StringComparison.OrdinalIgnoreCase)))
            .ToList().AsReadOnly();
    }

    // Prefer the active room. Otherwise expose a deterministic observed
    // reference, never present its artwork as available in the active room.
    public static AssetRoomContext? ReferenceContext(OverworldAssetDefinition asset, AssetRoomContext active)
    {
        ArgumentNullException.ThrowIfNull(asset);
        var contexts = asset.Kind == OverworldAssetKind.NativeObject
            ? asset.MatchingOverlayContexts ?? Array.Empty<AssetRoomContext>()
            : asset.ObservedContexts;
        return contexts.Contains(active) ? active : contexts.OrderBy(x=>x.Slot)
            .ThenBy(x=>x.Alternate).FirstOrDefault();
    }

    public OverworldAssetDefinition OverlayAt(AssetRoomContext room, int x, int y)
    {
        if ((uint)room.Slot >= 256 || (uint)x >= 10 || (uint)y >= 8)
            throw new ArgumentOutOfRangeException(nameof(room),"Outside native room bounds.");
        var overlay = room.Alternate
            ? (renderer.AlternateRooms.SingleOrDefault(a=>a.Room.Slot==room.Slot)
                ?? throw new ArgumentException("No native alternate room.")).Room.Overlay
            : renderer.Inventory.Overworld[room.Slot].Overlay;
        return Assets.Single(a=>a.Kind==OverworldAssetKind.OverlayTile && a.NativeId==overlay[y*10+x]);
    }

    // A removal operation is not a selectable catalog asset.
    private byte? RemovalFloor(AssetRoomContext room)
    {
        if(room.Alternate) return null;
        return renderer.Inventory.Rooms.SingleOrDefault(r=>r.Group==NativeRoomGroup.Overworld&&
            r.Slot==room.Slot&&r.Evidence==RoomEvidence.Primary)?.Stream?.Floor;
    }

    public OverworldAssetDefinition? RemovalGround(AssetRoomContext room) =>
        RemovalFloor(room) is byte floor?Assets.SingleOrDefault(a=>
            a.Kind==OverworldAssetKind.OverlayTile&&a.NativeId==floor):null;

    public DraftAppearance? RemovalAppearance(AssetRoomContext room,int page,Cell anchor)
    {
        if(room.Alternate) return null;
        var stream=renderer.Inventory.Rooms.SingleOrDefault(r=>r.Group==NativeRoomGroup.Overworld&&
            r.Slot==room.Slot&&r.Evidence==RoomEvidence.Primary)?.Stream;
        if(stream is null) return null;
        try
        {
            var evidence=NativeFootprintEvidence.Read(renderer,room);
            var (owner,member)=NativeTreePlacement.FindMember(evidence,anchor);
            if(NativeTreePlacement.RemovalAnchor(evidence,anchor)!=anchor) return null;
            var changes=NativeRoomReplay.Remove(stream,evidence,owner,member);
            var cells=changes.Select(c=>new FootprintCell(c.Cell.X-anchor.X,c.Cell.Y-anchor.Y)).ToArray();
            int left=cells.Min(c=>c.X),top=cells.Min(c=>c.Y);
            int width=(cells.Max(c=>c.X)-left+1)*16,height=(cells.Max(c=>c.Y)-top+1)*16;
            var pixels=new CgbPixel[width*height];
            for(int i=0;i<changes.Count;i++)
            {
                if(renderer.RenderMetatile(room.Slot,changes[i].After,page,room.Alternate).CompleteFrame() is not CgbFrame tile)
                    return null;
                for(int y=0;y<16;y++)
                    for(int x=0;x<16;x++)
                        pixels[((cells[i].Y-top)*16+y)*width+(cells[i].X-left)*16+x]=tile.At(x,y);
            }
            return new(cells,new CgbFrame(width,height,pixels));
        }
        catch(InvalidDataException) { return null; }
    }

    // Only the visible part is represented in the editor/project footprint.
    // This does not authorize removal; the native planner checks the command.
    public static DraftAppearance? RemovalFloorAppearance(CgbFrame tile,Cell anchor)
    {
        if(!NativeTreePlacement.HasVisibleAnchor(anchor)||tile.Width!=16||tile.Height!=16) return null;
        int columns=Math.Min(2,10-anchor.X),rows=Math.Min(2,8-anchor.Y);
        var cells=Enumerable.Range(0,rows).SelectMany(y=>
            Enumerable.Range(0,columns).Select(x=>new FootprintCell(x,y))).ToArray();
        return RemovalFloorAppearance(tile,cells);
    }

    public static DraftAppearance? RemovalFloorAppearance(CgbFrame tile,IReadOnlyList<FootprintCell> cells)
    {
        if(cells.Count==0||tile.Width!=16||tile.Height!=16||cells.Any(c=>c.X<0||c.Y<0)) return null;
        int width=(cells.Max(c=>c.X)+1)*16,height=(cells.Max(c=>c.Y)+1)*16;
        var pixels=new CgbPixel[width*height];
        for(int y=0;y<height;y++)
            for(int x=0;x<width;x++) pixels[y*width+x]=tile.At(x%16,y%16);
        return new(cells,new CgbFrame(width,height,pixels));
    }

    public OverworldAssetPreview Preview(OverworldAssetDefinition asset, AssetRoomContext room, int page,
        byte? inheritedTileset = null)
    {
        ArgumentNullException.ThrowIfNull(asset);
        if (!Assets.Any(a=>ReferenceEquals(a,asset)))
            throw new ArgumentException("Asset does not belong to this catalog.",nameof(asset));
        if (!asset.ObservedIn(room))
            return new(null,"Not observed in this room variant; contextual availability is unverified.");
        if (asset.Kind==OverworldAssetKind.NativeObject &&
            asset.MatchingOverlayContexts?.Contains(room)!=true)
            return new(null,"No matching authored native command and overlay positions in this context.");
        if (asset.Kind is OverworldAssetKind.OverlayTile or OverworldAssetKind.NativeObject)
        {
            var tile=renderer.RenderMetatile(room.Slot,asset.NativeId,page,room.Alternate,inheritedTileset);
            return new(tile.CompleteFrame(),tile.UnresolvedCount==0
                ? (asset.Kind==OverworldAssetKind.NativeObject
                    ? "Observed native command matches authored overlay positions in this context; placement not verified."
                    : "ROM-derived contextual graphic cell; not a verified placeable asset.")
                : string.Join(", ",tile.Subtiles.Where(t=>t.Gap!=GraphicsGap.None).Select(t=>t.Gap).Distinct()));
        }
        var macro=asset.Macro!;
        // First branch is an explicit base graphic candidate (not the
        // actual contextual placement or mixed runtime state).
        int left=macro.Cells.Min(c=>c.X), top=macro.Cells.Min(c=>c.Y);
        int width=(macro.Cells.Max(c=>c.X)-left+1)*16;
        int height=(macro.Cells.Max(c=>c.Y)-top+1)*16;
        var pixels=Enumerable.Repeat(new CgbPixel(0,0,false,true),checked(width*height)).ToArray();
        foreach(var cell in macro.Cells)
        {
            var tile=renderer.RenderMetatile(room.Slot,cell.MetatileCandidates[0],page,
                room.Alternate,inheritedTileset);
            var frame=tile.CompleteFrame();
            if(frame is null)
                return new(null,string.Join(", ",tile.Subtiles.Where(t=>t.Gap!=GraphicsGap.None)
                    .Select(t=>t.Gap).Distinct()));
            for(int y=0;y<16;y++)
                for(int x=0;x<16;x++)
                    pixels[((cell.Y-top)*16+y)*width+(cell.X-left)*16+x]=frame.At(x,y);
        }
        return new(new CgbFrame(width,height,pixels),macro.ContextRule==NativeMacroContextRule.Fixed
            ? "ROM-derived base macro footprint; placement not verified."
            : "ROM-derived first-branch candidate; actual appearance depends on underlying objects or room status.");
    }

    private static (string,OverworldAssetCategory) TileLabel(byte id) => id switch
    {
        0x04 => ("Short grass",OverworldAssetCategory.Terrain),
        0x09 => ("Rocky ground",OverworldAssetCategory.Terrain),
        0x25 => ("Tree top left",OverworldAssetCategory.Objects),
        0x26 => ("Tree top right",OverworldAssetCategory.Objects),
        0x27 => ("Tree bottom left",OverworldAssetCategory.Objects),
        0x28 => ("Tree bottom right",OverworldAssetCategory.Objects),
        _ => ($"Unclassified tile {id:X2}",OverworldAssetCategory.Unclassified)
    };

    private static (string,OverworldAssetCategory) MacroLabel(byte id) => id switch
    {
        0xF5 => ("Tree",OverworldAssetCategory.Objects),
        0xF6 => ("Two-door house",OverworldAssetCategory.Buildings),
        0xF7 => ("Large house",OverworldAssetCategory.Buildings),
        0xF8 => ("Catfish Maw entrance",OverworldAssetCategory.Buildings),
        0xF9 => ("Palace doorway",OverworldAssetCategory.Buildings),
        0xFA => ("Stone pig head",OverworldAssetCategory.Objects),
        0xFB => ("Palm tree",OverworldAssetCategory.Objects),
        0xFC => ("Walled pit",OverworldAssetCategory.Objects),
        0xFD => ("Small house",OverworldAssetCategory.Buildings),
        _ => ($"Unclassified macro {id:X2}",OverworldAssetCategory.Unclassified)
    };
}
