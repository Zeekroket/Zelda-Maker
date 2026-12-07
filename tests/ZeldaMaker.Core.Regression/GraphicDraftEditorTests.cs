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
        // Two-cell footprint with a negative anchor offset, using a square
        // four-cell graphic fixture for bounds and collision tests.
        var macro=CgbGraphics.RenderTile(bank,bank,palette,0,new CgbTileAttributes(0),true).Scale(4);
        var editor=new GraphicDraftEditor(session,(asset,r,page)=>
            asset==single?new DraftAppearance(new[]{new FootprintCell(0,0)},graphic):
            asset==two?new DraftAppearance(new[]{new FootprintCell(-1,0),new FootprintCell(0,0),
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
        check("draft-remove-history",editor.Remove(room,id!).Result==EditResult.Applied&&
            session.State.Placements.Count==0&&session.Undo()&&
            editor.Hit(room,new Cell(4,4),0)?.Id==id);
    }
}
