using ZeldaMaker.GameBoy;

internal static class NativeAlternateTests
{
    private static void Put(byte[] bytes,int bank,int offset,params byte[] values) =>
        values.CopyTo(bytes,bank*BankedRomReader.BankSize+offset);

    public static void Run(Action<string,bool> check)
    {
        var bytes = new byte[VerifiedRom.Size];
        var primary = new List<NativeOverworld>();
        var rooms = new List<NativeRoomRecord>();
        var context = new BackgroundContext(2,3,0,0x23,0x4000);
        int i=0;
        foreach (var (slot,status,operand,branch) in new (int,int,int,int)[]
        {
            (6,6,0x31F4,0x2DEE),(14,14,0x31C4,0x2DBE),
            (0x1B,0x2B,0x3204,0x2DFE),(0x2B,0x2B,0x3214,0x2E0E),
            (0x79,0x79,0x31E4,0x2DDE),(0x8C,0x8C,0x31D4,0x2DCE)
        })
        {
            Put(bytes,0,operand-12,0xFE,(byte)slot,0x20,0x0C,0xFA,(byte)status,0xD8,0xE6,0x10,0x28,0,0x01,0,0x43);
            int offset=0x1100+i*80;
            Put(bytes,0x20,branch,0xFE,(byte)slot,0x20,(byte)(slot==0x2B?0x10:0x0C),
                0xFA,(byte)status,0xD8,0xE6,0x10,0x28,0,0x21,(byte)offset,(byte)((offset+0x4000)>>8));
            Put(bytes,0x27,offset,(byte)(i+1));
            primary.Add(new(slot,new(0x26,0,80),new byte[80],context,null));
            rooms.Add(new(slot,NativeModelRules.RoomIdentity(slot,RoomEvidence.AlternateCandidate),
                NativeRoomGroup.Overworld,RoomEvidence.AlternateCandidate,new(new(0,operand),9,0x4300),
                new(9,0x300,0x303,11,0,Array.Empty<NativeCommand>()),null));
            i++;
        }
        Put(bytes,0x20,0x2E1C,0x3E,0x27,0xE0,0xD7);
        var result=NativeAlternateOverworldReader.Read(new BankedRomReader(bytes),primary,rooms);
        check("native-alternate-overworld-overlay", result.Count==6 &&
            result.All(x=>x.Room.Context.Animation==11 && x.Room.Overlay.Count==80 &&
                x.IsSelected(0x10) && !x.IsSelected(0x0F)) &&
            result.Single(x=>x.Room.Slot==0x1B).StatusSlot==0x2B &&
            result.Select((x,n)=>x.Room.Overlay[0]==n+1).All(x=>x) &&
            primary.All(x=>x.Overlay[0]==0 && x.Context.Animation==3));
        Put(bytes,0x20,0x2DEE+8,0x20);
        bool rejected=false;
        try { _=NativeAlternateOverworldReader.Read(new BankedRomReader(bytes),primary,rooms); }
        catch(InvalidDataException) { rejected=true; }
        check("native-alternate-overworld-guard",rejected);
    }
}
