namespace ZeldaMaker.GameBoy;

// Original native command references and authored-overlay observations.
// A matching graphic cell is not proof of runtime ownership or collision.
public sealed record NativeFootprintCell(int X,int Y,IReadOnlyList<byte> Candidates,byte? Overlay)
{
    public bool Matches => Overlay is byte id && Candidates.Contains(id);
}

public sealed record NativeCommandFootprint(NativeObjectBinding Binding,
    IReadOnlyList<NativeFootprintCell> Cells,string? Limitation)
{
    public bool CompleteMatch => Cells.Count>0 && Limitation is null && Cells.All(c=>c.Matches);
}

public sealed class NativeFootprintEvidence
{
    public IReadOnlyList<NativeCommandFootprint> Commands { get; }

    private NativeFootprintEvidence(IReadOnlyList<NativeCommandFootprint> commands) => Commands=commands;

    public IReadOnlyList<NativeCommandFootprint> At(int x,int y)
    {
        if((uint)x>=10||(uint)y>=8) throw new ArgumentOutOfRangeException(nameof(x));
        return Commands.Where(c=>c.Cells.Any(p=>p.X==x&&p.Y==y)).ToList().AsReadOnly();
    }

    public static NativeFootprintEvidence Read(LadxOverworldRenderer renderer,AssetRoomContext context)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        if((uint)context.Slot>=256) throw new ArgumentOutOfRangeException(nameof(context));
        var overlay=context.Alternate
            ? renderer.AlternateRooms.Single(a=>a.Room.Slot==context.Slot).Room.Overlay
            : renderer.Inventory.Overworld[context.Slot].Overlay;
        string variant=context.Alternate?"alternate-candidate":"primary";
        return Analyze(overlay,renderer.Inventory.Objects.Where(b=>b.Key.Slot==context.Slot &&
            b.Key.Variant==variant && b.Id.Group==NativeRoomGroup.Overworld),renderer.Macros);
    }

    public static NativeFootprintEvidence Analyze(IReadOnlyList<byte> overlay,
        IEnumerable<NativeObjectBinding> bindings,IReadOnlyList<NativeOverworldMacro> macros)
    {
        if(overlay.Count!=80) throw new ArgumentException("Expected 80 authored overlay cells.");
        var result=new List<NativeCommandFootprint>();
        foreach(var binding in bindings.OrderBy(b=>b.Key.Ordinal))
        {
            var command=binding.Command;
            var macro=macros.SingleOrDefault(m=>m.Id==binding.Id.Value);
            bool single=command.Kind==NativeCommandKind.Object;
            if(command.Kind is not (NativeCommandKind.Object or NativeCommandKind.HorizontalRun or NativeCommandKind.VerticalRun))
            {
                result.Add(new(binding,Array.Empty<NativeFootprintCell>(),"Not a graphic object command."));
                continue;
            }
            int position=single?command.Opcode:command.Operand1;
            int count=single?1:command.Opcode&15;
            int stride=single||macro is null?1:macro.RunStride??0;
            if(count==0||stride==0)
            {
                result.Add(new(binding,Array.Empty<NativeFootprintCell>(),"Unknown or empty native run."));
                continue;
            }
            IReadOnlyList<NativeMacroCell> relative=macro?.Cells ??
                Array.AsReadOnly(new[]{new NativeMacroCell(0,0,Array.AsReadOnly(new[]{binding.Id.Value}))});
            var cells=new List<NativeFootprintCell>();
            if(binding.Id.Value==0xF5&&macro is not null&&relative.Count==4&&
                relative.All(p=>p.X is 0 or 1&&p.Y is 0 or 1))
            {
                foreach(var member in NativeTreePlacement.CommandMembers(command))
                    foreach(var part in relative)
                    {
                        int address=member.Addresses[part.Y*2+part.X];
                        int x=(address&15)-1,y=(address>>4)-1;
                        byte? actual=NativeTreePlacement.IsVisibleAddress(address)?overlay[y*10+x]:null;
                        cells.Add(new(x,y,Array.AsReadOnly(part.MetatileCandidates.ToArray()),actual));
                    }
            }
            else
                for(int i=0;i<count;i++)
                    foreach(var part in relative)
                    {
                        int x=(position&15)+part.X+(command.Kind==NativeCommandKind.HorizontalRun?i*stride:0);
                        int y=(position>>4)+part.Y+(command.Kind==NativeCommandKind.VerticalRun?i*stride:0);
                        byte? actual=(uint)x<10&&(uint)y<8?overlay[y*10+x]:null;
                        cells.Add(new(x,y,Array.AsReadOnly(part.MetatileCandidates.ToArray()),actual));
                    }
            string? limitation=cells.Any(c=>c.Overlay is null)
                ?"Footprint extends beyond the visible room; native boundary behavior unresolved."
                :macro is not null && macro.ContextRule!=NativeMacroContextRule.Fixed
                    ?"Conditional macro alternatives; underlying objects or status required."
                    :null;
            result.Add(new(binding,cells.AsReadOnly(),limitation));
        }
        return new(result.AsReadOnly());
    }
}

// Read the exact native overworld physics table via its guarded loader
// operands. Matching flags do not establish all gameplay/placement semantics.
public static class NativeOverworldPhysics
{
    public static byte Read(VerifiedRom rom,byte objectId) => Read(rom.Reader,objectId);

    public static byte Read(BankedRomReader reader,byte objectId)
    {
        const int loader=0x2A09;
        if(reader.ReadByte(0,loader)!=0x3E||reader.ReadByte(0,loader+1)!=0x08||
            reader.ReadByte(0,loader+2)!=0xEA||reader.ReadUInt16(0,loader+3)!=0x2100||
            reader.ReadByte(0,loader+5)!=0x21)
            throw new InvalidDataException("Overworld physics loader guard failed.");
        int table=reader.ResolvePointer(8,reader.ReadUInt16(0,loader+6));
        return reader.CopyBytes(8,table,256)[objectId];
    }
}
