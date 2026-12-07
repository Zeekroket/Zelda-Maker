using ZeldaMaker.GameBoy;

internal static class OverworldAssetCatalogTests
{
    public static void Run(Action<string,bool> check)
    {
        var context=new BackgroundContext(2,3,0,0x23,0x4000);
        var room=new NativeOverworld(6,new(0x26,0,80),Enumerable.Repeat((byte)4,80).ToArray(),context,null);
        var alt=new NativeAlternateOverworld(6,0x10,room with
        {OverlayStorage=new(0x27,0x1100,0x1150),Overlay=Enumerable.Repeat((byte)9,80).ToArray()});
        var command=new NativeCommand(0,NativeCommandKind.Object,0,4,0,0,0,2);
        var bindings=new NativeObjectBinding[]
        {
            new(new(NativeDomain.Object,6,"primary",0),new(NativeRoomGroup.Overworld,4),command),
            new(new(NativeDomain.Object,6,"alternate-candidate",0),new(NativeRoomGroup.Overworld,0xF5),command with {Operand1=0xF5}),
            new(new(NativeDomain.Object,256,"primary",0),new(NativeRoomGroup.IndoorA,4),command)
        };
        var macro=new NativeOverworldMacro(0xF5,new(0x24,0),NativeMacroContextRule.UnderlyingObjects,2,
            Array.AsReadOnly(new[]{new NativeMacroCell(0,0,Array.AsReadOnly(new byte[]{1,2}))}));
        var assets=OverworldAssetCatalog.Build(new[]{room},new[]{alt},bindings,new[]{macro});
        check("catalog-native-identities",assets.Count==4 && assets.Select(a=>a.Id).Distinct().Count()==4 &&
            assets.Count(a=>a.NativeId==4)==2 &&
            assets.Single(a=>a.Kind==OverworldAssetKind.Macro).Macro==macro &&
            assets.Single(a=>a.Kind==OverworldAssetKind.NativeObject).MatchingOverlayContexts!.SequenceEqual(new[]{new AssetRoomContext(6,false)}) &&
            assets.All(a=>a.PlacementLimitation.Length>0));
        check("catalog-context-search",OverworldAssetCatalog.Filter(assets,"tree",null,new(6,true)).Count==1 &&
            OverworldAssetCatalog.Filter(assets,"tree",null,new(6,false)).Count==0 &&
            OverworldAssetCatalog.Filter(assets,"grass",OverworldAssetCategory.Terrain,new(6,false)).Count==2 &&
            OverworldAssetCatalog.Filter(assets,null,null,null).Count==4 &&
            OverworldAssetCatalog.Filter(assets,null,null,new(6,true)).Count==2);
        var grass=assets.Single(a=>a.Kind==OverworldAssetKind.OverlayTile&&a.NativeId==4);
        var tree=assets.Single(a=>a.Kind==OverworldAssetKind.Macro);
        check("catalog-reference-context",OverworldAssetCatalog.ReferenceContext(grass,new(6,false))==new AssetRoomContext(6,false) &&
            OverworldAssetCatalog.ReferenceContext(grass,new(6,true))==new AssetRoomContext(6,false) &&
            OverworldAssetCatalog.ReferenceContext(tree,new(6,false))==new AssetRoomContext(6,true) &&
            OverworldAssetCatalog.ReferenceContext(tree with {ObservedContexts=Array.Empty<AssetRoomContext>()},new(6,false)) is null);
        check("catalog-authored-overlay-match",OverworldAssetCatalog.MatchesAuthoredOverlay(command,4,room.Overlay) &&
            !OverworldAssetCatalog.MatchesAuthoredOverlay(command,4,alt.Room.Overlay) &&
            OverworldAssetCatalog.MatchesAuthoredOverlay(command with {Kind=NativeCommandKind.HorizontalRun,Opcode=0x83,Operand1=0x07,Operand2=4},4,room.Overlay) &&
            !OverworldAssetCatalog.MatchesAuthoredOverlay(command with {Kind=NativeCommandKind.HorizontalRun,Opcode=0x84,Operand1=0x07,Operand2=4},4,room.Overlay) &&
            !OverworldAssetCatalog.MatchesAuthoredOverlay(command with {Kind=NativeCommandKind.VerticalRun,Opcode=0xC2,Operand1=0x70,Operand2=4},4,room.Overlay));
    }
}
