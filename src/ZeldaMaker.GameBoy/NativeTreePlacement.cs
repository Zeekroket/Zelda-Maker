using ZeldaMaker.Core;

namespace ZeldaMaker.GameBoy;

public sealed record NativeTreePlacement(byte Position,byte ObjectId,IReadOnlyList<NativeByteEdit> OverlayEdits)
{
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
        if(macro.Id!=0xF5||macro.ContextRule!=NativeMacroContextRule.UnderlyingObjects||
            macro.Cells.Count!=4||!macro.Cells.Select(c=>(c.X,c.Y)).ToHashSet()
                .SetEquals(new[]{(0,0),(1,0),(0,1),(1,1)}))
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
            if(evidence.Commands.Any(c=>c.Cells.Any(p=>
                ((uint)p.X>=10||(uint)p.Y>=8)&&
                (((p.X+16*p.Y)&255)==position||
                (c.Binding.Id.Value==0xF5&&((p.X+16*p.Y-16)&255)==position)))))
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
