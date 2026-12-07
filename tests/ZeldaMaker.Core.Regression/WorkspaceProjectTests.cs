using ZeldaMaker.Core;
using ZeldaMaker.GameBoy;

internal static class WorkspaceProjectTests
{
    public static void Run(Action<string,bool> check)
    {
        var room=new RoomId("overworld",0xA2,"primary");
        var project=new WorkspaceProject("Demo","synthetic-source",
            new ProjectState(new ProjectId(Guid.NewGuid())),room);
        var id=new PlacementId(Guid.NewGuid());
        var placement=new Placement(id,new AssetId("fixture"),room,new Cell(1,2));
        bool before=!project.HasEdits && project.Session.CurrentRoom==room;
        bool applied=project.Session.Apply(new PlacementChange(id,null,placement))==EditResult.Applied;
        project.Session.Navigate(new RoomId("overworld",0xA3,"primary"));
        bool dirty=project.HasEdits && project.Session.State.Placements.ContainsKey(id);
        bool undo=project.Session.Undo()&&!project.HasEdits;
        bool redo=project.Session.Redo()&&project.HasEdits;
        check("workspace-project-session",before&&applied&&dirty&&undo&&redo);
        var macro=new NativeOverworldMacro(0xFC,new(0x24,0),NativeMacroContextRule.Fixed,null,
            new[]{new NativeMacroCell(-1,0,new byte[]{1}),new NativeMacroCell(0,0,new byte[]{2}),
                new NativeMacroCell(0,1,new byte[]{3})});
        var asset=new OverworldAssetDefinition(new AssetId("fixture-macro"),"Fixture",OverworldAssetKind.Macro,
            OverworldAssetCategory.Objects,0xFC,Array.Empty<AssetRoomContext>(),macro,"Not qualified");
        var footprint=AssetFootprint.Cells(asset);
        check("workspace-footprint-bounds",footprint.Count==3&&
            AssetFootprint.Fits(footprint,new Cell(1,6))&&
            !AssetFootprint.Fits(footprint,new Cell(0,6))&&
            !AssetFootprint.Fits(footprint,new Cell(1,7))&&
            !AssetFootprint.Fits(footprint,new Cell(int.MaxValue,0))&&
            !AssetFootprint.Fits(Array.Empty<FootprintCell>(),new Cell(1,1)));
    }
}
