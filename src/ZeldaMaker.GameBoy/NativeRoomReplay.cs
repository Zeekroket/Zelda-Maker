using ZeldaMaker.Core;

namespace ZeldaMaker.GameBoy;

// Reference-derived room-object writes, in native execution order. The
// authored overlay is separate from the runtime object buffer. Do not use
// it as hidden ground or assume every runtime object is drawn identically.
// This replay models visible object values, not entities, warp registration,
// destroyable-object backups, room-status changes or other side effects.
public static class NativeRoomReplay
{
    public sealed record Write(NativeCommandFootprint Owner,int Address,int? TreeStart,
        IReadOnlyList<byte> Candidates,bool ConditionalTree);
    public sealed record Change(Cell Cell,byte Before,byte After);

    public static IReadOnlyList<Write> Writes(NativeFootprintEvidence evidence)
    {
        var writes=new List<Write>();
        foreach(var owner in evidence.Commands)
        {
            var command=owner.Binding.Command;
            if(owner.Cells.Count==0)
                throw new InvalidDataException("Room contains an unresolved object footprint.");
            if(owner.Binding.Id.Value==0xF5)
            {
                var members=NativeTreePlacement.CommandMembers(command);
                if(owner.Cells.Count!=members.Count*4)
                    throw new InvalidDataException("Native tree write mapping is unresolved.");
                for(int i=0;i<members.Count;i++)
                    for(int j=0;j<4;j++)
                    {
                        var part=owner.Cells.Skip(i*4).Take(4).Single(p=>
                            p.X==(members[i].Addresses[j]&15)-1&&p.Y==(members[i].Addresses[j]>>4)-1);
                        writes.Add(new(owner,members[i].Addresses[j],members[i].Start,part.Candidates,true));
                    }
                continue;
            }
            bool direct=command.Kind==NativeCommandKind.Object;
            if(owner.Binding.Id.Value>=0xF5)
            {
                // Non-tree macros use full-address relative offsets, not
                // the tree handler's low-byte adjustment. Unresolved runs
                // are rejected by footprint analysis rather than guessed.
                if(!direct) throw new InvalidDataException("Unresolved non-tree macro run.");
                foreach(var part in owner.Cells)
                    writes.Add(new(owner,0x11+part.X+16*part.Y,null,part.Candidates,false));
                continue;
            }
            // Ordinary writes use a full-address initial addition. A
            // horizontal run increments the address, while a vertical
            // run additionally advances the low byte by fifteen.
            int address=0x11+(direct?command.Opcode:command.Operand1);
            int count=direct?1:command.Opcode&15;
            if(count==0) throw new InvalidDataException("Empty native object run.");
            IReadOnlyList<byte> candidates=NativeCellReplacement.Ordinary(owner.Binding.Id.Value)
                ?new[]{owner.Binding.Id.Value}:Array.Empty<byte>();
            for(int i=0;i<count;i++)
            {
                writes.Add(new(owner,address,null,candidates,false));
                address++;
                if(command.Kind==NativeCommandKind.VerticalRun)
                    address=(address&~255)|((address+15)&255);
            }
        }
        return writes.AsReadOnly();
    }

    private static bool IsMember(Write write,NativeCommandFootprint owner,NativeTreeMember member) =>
        write.Owner==owner&&write.TreeStart==member.Start;

    // Last writer wins, including overlapping native commands and members.
    public static Cell? Anchor(IReadOnlyList<Write> writes,NativeCommandFootprint owner,NativeTreeMember member) =>
        member.VisibleCells.Where(cell=>
        {
            var last=writes.LastOrDefault(w=>w.Address==0x11+cell.X+16*cell.Y);
            return last is not null&&IsMember(last,owner,member);
        }).OrderBy(c=>c.Y).ThenBy(c=>c.X).FirstOrDefault();

    private static byte? Apply(Write write,byte? prior)
    {
        if(!write.ConditionalTree)
            return write.Candidates.Count==1?write.Candidates[0]:null;
        if(prior is not byte value||write.Candidates.Count is not(2 or 3)) return null;
        int choice=value<0x10?0:write.Candidates.Count==3&&value>=0x8A?2:1;
        return write.Candidates[choice];
    }

    // Re-evaluate the exact native writes with one member omitted.
    // F5 chooses each tile from that same address's previous value, so
    // other visible addresses cannot be affected by this omission.
    public static IReadOnlyList<Change> Remove(NativeRoomStream stream,NativeFootprintEvidence evidence,
        NativeCommandFootprint owner,NativeTreeMember member)
    {
        var writes=Writes(evidence);
        var changes=new List<Change>();
        foreach(int address in member.Addresses.Where(NativeTreePlacement.IsVisibleAddress).Distinct())
        {
            byte? before=stream.Floor,after=stream.Floor;
            bool diverged=false;
            foreach(var write in writes.Where(w=>w.Address==address))
            {
                before=Apply(write,before);
                if(IsMember(write,owner,member)) {diverged=true;continue;}
                after=Apply(write,after);
                // A later unconditional write overwrites both values,
                // even if its runtime value is not known in this context.
                if(!write.ConditionalTree) diverged=false;
            }
            if(!diverged) continue;
            if(before is not byte b||after is not byte a)
                throw new InvalidDataException("Original or revealed object value is unresolved.");
            if(b!=a) changes.Add(new(NativeTreePlacement.VisibleCell(address),b,a));
        }
        if(changes.Count==0) throw new InvalidDataException("Tree removal has no resolved visible change.");
        return changes.AsReadOnly();
    }
}
