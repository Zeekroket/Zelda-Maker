using ZeldaMaker.GameBoy;

internal static class NativeFootprintEvidenceTests
{
    public static void Run(Action<string,bool> check)
    {
        var overlay=new byte[80];overlay[11]=4;overlay[12]=4;overlay[13]=4;
        overlay[22]=5;overlay[23]=6;
        NativeObjectBinding Binding(int ordinal,byte id,NativeCommand command)=>
            new(new(NativeDomain.Object,0,"primary",ordinal),new(NativeRoomGroup.Overworld,id),command);
        var bindings=new[]
        {
            Binding(0,4,new(10,NativeCommandKind.HorizontalRun,0x83,0x11,4,0,0,3)),
            Binding(1,0xFC,new(13,NativeCommandKind.Object,0x23,0xFC,0,0,0,2)),
            Binding(2,4,new(15,NativeCommandKind.Object,0x12,4,0,0,0,2)),
            Binding(3,4,new(17,NativeCommandKind.VerticalRun,0xC2,0x70,4,0,0,3))
        };
        var macro=new NativeOverworldMacro(0xFC,new(0x24,0),NativeMacroContextRule.Fixed,null,
            new[]{new NativeMacroCell(-1,0,new byte[]{5}),new NativeMacroCell(0,0,new byte[]{6})});
        var evidence=NativeFootprintEvidence.Analyze(overlay,bindings,new[]{macro});
        check("native-footprint-observations",evidence.Commands.Count==4 &&
            evidence.Commands[0].CompleteMatch&&evidence.Commands[1].CompleteMatch&&
            evidence.Commands[1].Cells[0].X==2&&evidence.At(2,1).Count==2&&
            evidence.Commands[3].Cells.Any(c=>c.Overlay is null)&&!evidence.Commands[3].CompleteMatch&&
            evidence.Commands[3].Limitation is not null);
        var bytes=new byte[9*BankedRomReader.BankSize];
        new byte[]{0x3E,8,0xEA,0,0x21,0x21,0,0x42}.CopyTo(bytes,0x2A09);
        bytes[8*BankedRomReader.BankSize+0x200+4]=7;
        bool correct=NativeOverworldPhysics.Read(new BankedRomReader(bytes),4)==7;
        bytes[0x2A09]=0;
        bool rejected=false;
        try { _=NativeOverworldPhysics.Read(new BankedRomReader(bytes),4); }
        catch(InvalidDataException) { rejected=true; }
        check("native-overworld-physics-guard",correct&&rejected);
    }
}
