using ZeldaMaker.Core;
using ZeldaMaker.GameBoy;

internal static class GraphicDraftEditorTests
{
    public static void Run(Action<string,bool> check)
    {
        var room=new RoomId("overworld",0xA2,"primary");
        var otherRoom=new RoomId("overworld",0xA3,"primary");
        var session=new EditorSession(new ProjectState(new ProjectId(Guid.NewGuid())),room);
        var single=new AssetId("fixture-one");
        var two=new AssetId("fixture-two");
        var bank=new byte[CgbGraphics.VramBankSize];
        var palette=new byte[CgbGraphics.PaletteBytes];
        palette[0]=0x1F;
        var graphic=CgbGraphics.RenderTile(bank,bank,palette,0,new CgbTileAttributes(0),true).Scale(2);
        // Four-cell graphic fixture with negative anchor offset.
        var macro=CgbGraphics.RenderTile(bank,bank,palette,0,new CgbTileAttributes(0),true).Scale(4);
        var editor=new GraphicDraftEditor(session,(asset,r,page,anchor)=>
            asset==single?new DraftAppearance(new[]{new FootprintCell(0,0)},graphic):
            asset==two||asset==NativeTreePlacement.RemovalAsset?new DraftAppearance(new[]{new FootprintCell(-1,0),new FootprintCell(0,0),
                new FootprintCell(-1,1),new FootprintCell(0,1)},macro):null);
        bool applied=editor.Place(room,two,new Cell(3,3),0).Result==EditResult.Applied;
        var id=editor.Hit(room,new Cell(2,4),0)?.Id;
        check("draft-place-hit",applied&&id is not null&&editor.Hit(room,new Cell(3,3),0)?.Id==id&&
            editor.Hit(otherRoom,new Cell(3,3),0) is null&&session.State.Placements.Count==1);
        var before=session.State;
        bool reject=editor.Place(room,single,new Cell(2,4),0).Result==EditResult.InvalidChange&&
            editor.Place(room,two,new Cell(0,3),0).Result==EditResult.InvalidChange&&
            editor.Place(room,new AssetId("missing"),new Cell(0,0),0).Result==EditResult.InvalidChange;
        check("draft-atomic-rejection",reject&&ReferenceEquals(session.State,before));
        bool moved=editor.Move(room,id!,new Cell(5,3),0).Result==EditResult.Applied&&
            editor.Hit(room,new Cell(2,4),0) is null&&editor.Hit(room,new Cell(4,4),0)?.Id==id;
        bool undone=session.Undo()&&editor.Hit(room,new Cell(2,4),0)?.Id==id;
        bool noChange=editor.Place(room,two,new Cell(3,3),0).Result==EditResult.EmptyOrNoChange;
        check("draft-move-history",moved&&undone&&noChange&&session.CanRedo&&session.Redo()&&
            editor.Hit(room,new Cell(4,4),0)?.Id==id);
        var original=new CgbBackgroundGraphics(bank,bank,new byte[64],new byte[1024],
            new byte[1024],true).RenderRoom(new byte[80]);
        var composite=editor.Compose(room,original,0);
        check("draft-pixel-composition",composite.Width==160&&composite.Height==128&&
            Enumerable.Range(0,160*128).All(i=>composite.At(i%160,i/160).ColorWord==
                ((i%160>=64&&i%160<96&&i/160>=48&&i/160<80)?0x1F:0))&&
            original.Pixels.All(p=>p.ColorWord==0)&&
            editor.Compose(otherRoom,original,0).Pixels.SequenceEqual(original.Pixels));
        check("draft-drag-anchor",GraphicDraftEditor.TryDragAnchor(new Cell(5,3),new Cell(4,4),
            new Cell(6,5),out var destination)&&destination==new Cell(7,4)&&
            !GraphicDraftEditor.TryDragAnchor(new Cell(0,0),new Cell(1,1),new Cell(0,0),out _)&&
            editor.MoveError(room,id!,new Cell(0,0),0) is not null&&
            editor.PlaceError(room,single,new Cell(4,4),0) is not null&&
            editor.MoveError(room,id!,new Cell(7,4),0) is null);
        check("draft-remove-history",editor.Remove(room,id!).Result==EditResult.Applied&&
            session.State.Placements.Count==0&&session.Undo()&&
            editor.Hit(room,new Cell(4,4),0)?.Id==id);
        var removal=NativeTreePlacement.RemovalAsset;
        bool removed=editor.Place(room,removal,new Cell(3,3),0).Result==EditResult.Applied;
        var removalId=editor.Hit(room,new Cell(3,3),0)?.Id;
        var clippedSession=new EditorSession(new ProjectState(new ProjectId(Guid.NewGuid())),room);
        var clippedEditor=new GraphicDraftEditor(clippedSession,(asset,r,page,anchor)=>
            asset==removal?OverworldAssetCatalog.RemovalFloorAppearance(graphic,anchor):null);
        bool clippedApplied=clippedEditor.Place(room,removal,new Cell(9,7),0).Result==EditResult.Applied;
        clippedEditor.ValidateRestoredState();
        var clippedFrame=clippedEditor.Compose(room,original,0);
        check("draft-clipped-removal",clippedApplied&&clippedEditor.Hit(room,new Cell(9,7),0)?.Asset==removal&&
            clippedEditor.Hit(room,new Cell(8,7),0) is null&&clippedFrame.At(159,127).ColorWord==0x1F&&
            clippedFrame.At(143,127).ColorWord==0&&clippedSession.Undo()&&clippedSession.Redo());
        var leftAppearance=OverworldAssetCatalog.RemovalFloorAppearance(graphic,
            new[]{new FootprintCell(0,0),new FootprintCell(0,1)});
        check("draft-left-top-removal-preview",leftAppearance is not null&&
            leftAppearance.Frame.Width==16&&leftAppearance.Frame.Height==32&&
            leftAppearance.Cells.Count==2&&AssetFootprint.Fits(leftAppearance.Cells,new Cell(0,2)));
        check("draft-original-removal-history",removed&&removalId is not null&&
            editor.Move(room,removalId,new Cell(3,4),0).Result==EditResult.InvalidChange&&
            session.Undo()&&editor.Hit(room,new Cell(3,3),0) is null&&
            session.Redo()&&editor.Hit(room,new Cell(3,3),0)?.Asset==removal);
    }
}
