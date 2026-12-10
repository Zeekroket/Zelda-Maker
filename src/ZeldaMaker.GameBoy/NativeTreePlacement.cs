using ZeldaMaker.Core;

namespace ZeldaMaker.GameBoy;

public sealed record NativeTreePlacement(byte Position,byte ObjectId,IReadOnlyList<NativeByteEdit> OverlayEdits,int? RemovedCommandOffset=null)
{
    public static AssetId RemovalAsset { get; }=new("ladx-us-v1.2/overworld/operation/remove-tree");

    // The guarded F5 handler advances by two cells along the run axis.
    // These are raw nominal anchors, not a reconstruction of clipped trees.
    public static IReadOnlyList<Cell> CommandAnchors(NativeCommand command)
    {
        bool direct=command.Kind==NativeCommandKind.Object;
        if(direct?command.Operand1!=0xF5:command.Operand2!=0xF5||
            command.Kind is not(NativeCommandKind.HorizontalRun or NativeCommandKind.VerticalRun))
            throw new InvalidDataException("Not a native tree command.");
        int position=direct?command.Opcode:command.Operand1;
        int count=direct?1:command.Opcode&15;
        if(count==0) throw new InvalidDataException("Empty tree run.");
        return Enumerable.Range(0,count).Select(i=>new Cell(
            (position&15)+(command.Kind==NativeCommandKind.HorizontalRun?2*i:0),
            (position>>4)+(command.Kind==NativeCommandKind.VerticalRun?2*i:0))).ToArray();
    }

    public static bool CompleteVisible(Cell anchor) => anchor.X<=8&&anchor.Y<=6;

    // Right/bottom clipping writes only into the native one-cell border.
    // Left/top wrapped starts and any run beyond that border stay blocked.
    public static bool HasVisibleAnchor(Cell anchor) => anchor.X<10&&anchor.Y<8;

    public static void VerifyPaddedBorder(BankedRomReader reader)
    {
        // Resolve the revision's own room-completion call rather than
        // assuming the reference revision's bank-01 routine address.
        // Match the three bank-selected calls in the bounded loader region.
        bool BankCall(int at,byte bank) =>
            reader.ReadByte(0,at)==0x3E&&reader.ReadByte(0,at+1)==bank&&
            reader.ReadByte(0,at+2)==0xEA&&reader.ReadUInt16(0,at+3)==0x2100&&
            reader.ReadByte(0,at+5)==0xCD;
        var calls=Enumerable.Range(0x3200,0x180).Where(at=>
            BankCall(at,1)&&BankCall(at+8,0x36)&&BankCall(at+16,0x21)&&
            reader.ReadByte(0,at+24)==0xC3).ToArray();
        if(calls.Length!=1)
            throw new InvalidDataException("Native room border call site is unresolved.");
        int handler=reader.ResolvePointer(1,reader.ReadUInt16(0,calls[0]+6));
        // Guard the native table iterator and its write to the padded
        // object area, including its termination and loop branches.
        if(reader.ReadByte(1,handler)!=0x01||
            reader.ReadByte(1,handler+3)!=0x0A||
            reader.ReadByte(1,handler+4)!=0xFE||reader.ReadByte(1,handler+5)!=0xFF||
            reader.ReadByte(1,handler+6)!=0x28||reader.ReadByte(1,handler+7)!=0x0C||
            reader.ReadByte(1,handler+11)!=0x21||reader.ReadUInt16(1,handler+12)!=0xD700||
            reader.ReadByte(1,handler+14)!=0x19||
            reader.ReadByte(1,handler+15)!=0x36||reader.ReadByte(1,handler+16)!=0xFF||
            reader.ReadByte(1,handler+17)!=0x03||
            reader.ReadByte(1,handler+18)!=0x18||reader.ReadByte(1,handler+19)!=0xEF||
            reader.ReadByte(1,handler+20)!=0xC9)
            throw new InvalidDataException("Native room border guard failed.");
        int table=reader.ResolvePointer(1,reader.ReadUInt16(1,handler+1));
        var expected=Enumerable.Range(0,12).Concat(Enumerable.Range(1,8)
            .SelectMany(y=>new[]{16*y,16*y+11})).Concat(Enumerable.Range(0x90,12))
            .Append(0xFF).Select(x=>(byte)x).ToArray();
        if(!reader.CopyBytes(1,table,expected.Length).SequenceEqual(expected))
            throw new InvalidDataException("Native room border coordinates are unresolved.");
    }

    public static Cell RemovalAnchor(NativeFootprintEvidence evidence,Cell selected)
    {
        var owners=evidence.At(selected.X,selected.Y);
        if(owners.Count!=1||owners[0].Binding.Id.Value!=0xF5)
            throw new InvalidDataException("Select a uniquely owned original tree.");
        var anchors=CommandAnchors(owners[0].Binding.Command);
        if(!anchors.All(HasVisibleAnchor))
            throw new InvalidDataException("Tree command extends beyond the verified padded border.");
        var matches=anchors.Where(a=>selected.X>=a.X&&selected.X<=a.X+1&&
            selected.Y>=a.Y&&selected.Y<=a.Y+1).ToArray();
        if(matches.Length!=1)
            throw new InvalidDataException("Original tree anchor is unresolved.");
        return matches[0];
    }

    private static bool IsBaseTree(NativeOverworldMacro macro) =>
        macro.Id==0xF5&&macro.ContextRule==NativeMacroContextRule.UnderlyingObjects&&
        macro.Cells.Count==4&&macro.Cells.Select(c=>(c.X,c.Y)).ToHashSet()
            .SetEquals(new[]{(0,0),(1,0),(0,1),(1,1)});

    private static bool BoundaryAlias(NativeFootprintEvidence evidence,int position,NativeCommandFootprint? verifiedOwner=null) =>
        evidence.Commands.Any(c=>c!=verifiedOwner&&c.Cells.Any(p=>
            ((uint)p.X>=10||(uint)p.Y>=8)&&
            (((p.X+16*p.Y)&255)==position||
            (c.Binding.Id.Value==0xF5&&((p.X+16*p.Y-16)&255)==position))));

    // Remove a base tree on untouched ordinary floor, including the visible
    // part at the right/bottom padded border. Other clipped/wrapped, overlap
    // and conditional variants remain blocked.
    public static NativeTreePlacement PlanRemoval(NativeRoomRecord room,NativeOverworld overlay,
        NativeFootprintEvidence evidence,NativeOverworldMacro macro,Cell anchor,
        Func<byte,byte> physics,bool storageExclusive,IReadOnlyList<NativeEntity> entities,
        IReadOnlyList<NativeWarp> incoming)
    {
        if(room.Group!=NativeRoomGroup.Overworld||room.Evidence!=RoomEvidence.Primary||
            room.Slot!=overlay.Slot||room.Stream is null||!storageExclusive||
            room.Slot==0x97||room.Stream.Floor>=0x10||physics(room.Stream.Floor)!=0)
            throw new InvalidDataException("Original tree floor or storage is not verified.");
        if(!HasVisibleAnchor(anchor)||!IsBaseTree(macro))
            throw new InvalidDataException("Tree anchor lies outside the visible room.");
        if(RemovalAnchor(evidence,anchor)!=anchor||evidence.Commands.Any(c=>c.Cells.Count==0))
            throw new InvalidDataException("Original tree ownership is unresolved.");
        var owner=evidence.At(anchor.X,anchor.Y).Single();
        var command=owner.Binding.Command;
        var anchors=CommandAnchors(command);
        if(!anchors.Contains(anchor)||!anchors.All(HasVisibleAnchor)||
            owner.Cells.Count!=4*anchors.Count||
            (command.Kind==NativeCommandKind.Object?command.Length!=2:
                command.Length!=3||macro.RunStride!=2)||
            !room.Stream.Commands.Contains(command))
            throw new InvalidDataException("Original tree command is unresolved.");
        var edits=new List<NativeByteEdit>(4);
        foreach(var part in macro.Cells)
        {
            int x=anchor.X+part.X,y=anchor.Y+part.Y,index=y*10+x,position=y*16+x;
            if(x>=10||y>=8) continue; // Only the verified padded border is excluded.
            byte before=overlay.Overlay[index];
            var owners=evidence.At(x,y);
            if(owners.Count!=1||owners[0]!=owner||part.MetatileCandidates.Count==0||
                before!=part.MetatileCandidates[0]||physics(before)!=1||
                entities.Any(e=>e.Position==position)||
                incoming.Any(w=>w.ArrivalX/16==x&&Math.Abs(w.ArrivalY/16-y)<=1)||
                // The selected command's anchors were checked above. Its
                // own padded cells cannot alias its visible cells; keep the
                // conservative alias check for every other command.
                BoundaryAlias(evidence,position,owner))
                throw new InvalidDataException("Tree overlaps other native records or has unresolved underlying ground.");
            edits.Add(new(overlay.OverlayStorage.Bank*BankedRomReader.BankSize+
                overlay.OverlayStorage.Start+index,before,room.Stream.Floor));
        }
        return new((byte)(anchor.Y*16+anchor.X),macro.Id,edits.AsReadOnly(),command.Offset);
    }

    // Place a real tree macro after the authored commands, retaining the
    // underlying ground. The native handler selects its base appearance when
    // each underlying object ID is below 10h. No overlap/bush variants yet.
    public static NativeTreePlacement Plan(NativeRoomRecord room,NativeOverworld overlay,
        NativeFootprintEvidence evidence,NativeOverworldMacro macro,Cell anchor,
        Func<byte,byte> physics,bool storageExclusive,IReadOnlyList<NativeEntity> entities,
        IReadOnlyList<NativeWarp> incoming)
    {
        if(room.Group!=NativeRoomGroup.Overworld||room.Slot!=overlay.Slot||
            room.Stream is null||!storageExclusive)
            throw new InvalidDataException("Room has no exclusive native storage.");
        if(!IsBaseTree(macro))
            throw new InvalidDataException("This compound object needs its own native placement rule.");
        // Preserve the outer room boundary and do not cover original entities
        // or known arrival positions. This is not global route validation.
        if(anchor.X<1||anchor.X>7||anchor.Y<1||anchor.Y>5)
            throw new InvalidDataException("Tree needs a complete interior two-by-two footprint.");
        if(evidence.Commands.Any(c=>c.Cells.Count==0))
            throw new InvalidDataException("Room contains an unresolved object footprint.");
        var edits=new List<NativeByteEdit>(4);
        foreach(var part in macro.Cells)
        {
            int x=anchor.X+part.X,y=anchor.Y+part.Y,index=y*10+x,position=y*16+x;
            byte before=overlay.Overlay[index];
            if(before>=0x10||physics(before)!=0||(room.Slot==0x97&&before==9)||
                part.MetatileCandidates.Count==0||physics(part.MetatileCandidates[0])!=1)
                throw new InvalidDataException("Tree needs ordinary ground and a resolved solid base appearance.");
            if(entities.Any(e=>e.Position==position)||
                incoming.Any(w=>w.ArrivalX/16==x&&Math.Abs(w.ArrivalY/16-y)<=1))
                throw new InvalidDataException("Tree would cover an original entity or known warp arrival.");
            var owners=evidence.At(x,y);
            // Detect possible addressing aliases from commands beyond the
            // nominal canvas; do not infer empty ground from clipping.
            if(BoundaryAlias(evidence,position))
                throw new InvalidDataException("Ground has an unresolved boundary object.");
            bool ordinary=owners.Count==1&&owners[0].CompleteMatch&&
                owners[0].Binding.Id.Value==before;
            if(!ordinary&&(owners.Count!=0||room.Stream.Floor!=before))
                throw new InvalidDataException("Tree ground has no unambiguous original native binding.");
            edits.Add(new(overlay.OverlayStorage.Bank*BankedRomReader.BankSize+
                overlay.OverlayStorage.Start+index,before,part.MetatileCandidates[0]));
        }
        return new((byte)(anchor.Y*16+anchor.X),macro.Id,edits.AsReadOnly());
    }
}
