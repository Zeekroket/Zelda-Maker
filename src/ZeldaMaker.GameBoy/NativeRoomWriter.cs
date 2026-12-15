namespace ZeldaMaker.GameBoy;

// Preserve untouched native commands byte-for-byte and in original order.
// Only an affected ordinary run is split; no global recompression.
public static class NativeRoomWriter
{
    public static byte[] Rewrite(BankedRomReader reader,NativeRoomStream stream,IReadOnlyList<NativeCellPlan> plans,IReadOnlyList<NativeTreePlacement>? trees=null)
    {
        var byOperand=plans.ToLookup(p=>p.StreamOffset);
        var bytes=new List<byte>{stream.Animation,stream.Floor};
        int used=0;
        var removals=(trees??Array.Empty<NativeTreePlacement>())
            .Where(t=>t.RemovedCommandOffset.HasValue).GroupBy(t=>t.RemovedCommandOffset!.Value)
            .ToDictionary(g=>g.Key,g=>g.ToArray());
        foreach(var command in stream.Commands)
        {
            int operand=stream.Bank*BankedRomReader.BankSize+command.Offset+command.Length-1;
            var changes=byOperand[operand].ToArray();
            if(removals.Remove(command.Offset,out var removedTrees))
            {
                if(changes.Length!=0) throw new InvalidDataException("Conflicting native tree edits.");
                var members=NativeTreePlacement.CommandMembers(command);
                if(!NativeTreePlacement.CanRewrite(command))
                    throw new InvalidDataException("Native tree run leaves room object memory.");
                var positions=members.Select(m=>NativeTreePlacement.EncodedPosition(m.Start)).ToArray();
                var removed=removedTrees.Select(t=>t.Position).ToHashSet();
                if(removed.Count!=removedTrees.Length||
                    removedTrees.Any(t=>t.ObjectId!=0xF5||!positions.Contains(t.Position))||
                    (command.Kind==NativeCommandKind.Object?command.Length!=2:command.Length!=3))
                    throw new InvalidDataException("Invalid removed tree command.");
                // Retain contiguous surviving members in the original order.
                // A shortened run may become one or more direct commands.
                for(int i=0;i<positions.Length;)
                {
                    if(removed.Contains(positions[i])) {i++;continue;}
                    int end=i+1;
                    while(end<positions.Length&&!removed.Contains(positions[end])) end++;
                    if(end-i>1||!NativeTreePlacement.CanEncodeDirect(positions[i]))
                        bytes.Add((byte)((command.Kind==NativeCommandKind.VerticalRun?0xC0:0x80)|(end-i)));
                    bytes.Add(positions[i]);bytes.Add(0xF5);
                    i=end;
                }
                continue;
            }
            if(changes.Length==0)
            {
                bytes.AddRange(reader.CopyBytes(stream.Bank,command.Offset,command.Length));
                continue;
            }
            used+=changes.Length;
            if(command.Kind==NativeCommandKind.Object)
            {
                if(changes.Length!=1||changes[0].RunIndex!=-1||changes[0].Before!=command.Operand1)
                    throw new InvalidDataException("Invalid direct-cell plan.");
                bytes.Add(command.Opcode);bytes.Add(changes[0].After);
                continue;
            }
            if(command.Kind is not(NativeCommandKind.HorizontalRun or NativeCommandKind.VerticalRun))
                throw new InvalidDataException("Non-object command cannot be rewritten.");
            int count=command.Opcode&15;
            var ids=Enumerable.Repeat(command.Operand2,count).ToArray();
            var seen=new HashSet<int>();
            foreach(var change in changes)
            {
                if((uint)change.RunIndex>=count||!seen.Add(change.RunIndex)||change.Before!=command.Operand2)
                    throw new InvalidDataException("Invalid run-cell plan.");
                ids[change.RunIndex]=change.After;
            }
            bool vertical=command.Kind==NativeCommandKind.VerticalRun;
            int x=command.Operand1&15,y=command.Operand1>>4;
            if(count==0||x+(vertical?0:count-1)>=10||y+(vertical?count-1:0)>=8)
                throw new InvalidDataException("Run extends beyond room.");
            for(int i=0;i<count;)
            {
                int end=i+1;
                while(end<count&&ids[end]==ids[i]) end++;
                int position=command.Operand1+i*(vertical?16:1);
                if(end-i>1) bytes.Add((byte)((vertical?0xC0:0x80)|(end-i)));
                bytes.Add((byte)position);bytes.Add(ids[i]);
                i=end;
            }
        }
        if(used!=plans.Count||removals.Count!=0) throw new InvalidDataException("Unmatched native cell plan.");
        if(trees is not null)
            foreach(var tree in trees.Where(t=>!t.RemovedCommandOffset.HasValue))
            {
                if(tree.ObjectId!=0xF5||(tree.Position&15)>7||(tree.Position>>4)>5||
                    (tree.Position&15)==0||(tree.Position>>4)==0)
                    throw new InvalidDataException("Invalid appended tree command.");
                bytes.Add(tree.Position);bytes.Add(tree.ObjectId);
            }
        bytes.Add(0xFE);
        return bytes.ToArray();
    }

    // Encode the verified room pointer and stream transaction. The caller
    // selects a bounded, independently verified destination.
    public static IReadOnlyList<NativeByteEdit> StorageEdits(BankedRomReader reader,
        NativeRoomRecord record,int offset,byte[] bytes)
    {
        var stream=record.Stream??throw new InvalidDataException("Missing room stream.");
        var pointer=record.Pointer.Location;
        if(record.Pointer.DataBank!=stream.Bank||
            reader.ReadUInt16(pointer.Bank,pointer.Offset)!=record.Pointer.Address||
            record.Pointer.Address!=0x4000+stream.Start)
            throw new InvalidDataException("Original room pointer mismatch.");
        if(offset<0||bytes.Length>BankedRomReader.BankSize-offset||
            (offset==stream.Start&&bytes.Length>stream.EndExclusive-stream.Start))
            throw new InvalidDataException("Room stream exceeds its allocation.");
        var edits=new List<NativeByteEdit>();
        if(offset!=stream.Start)
        {
            // No in-place overwrite of another allocation. The revision
            // guard establishes capacity; this is its per-room byte check.
            if(reader.CopyBytes(stream.Bank,offset,bytes.Length).Any(b=>b!=0))
                throw new InvalidDataException("Relocation destination is not empty.");
            Add(pointer.Bank,pointer.Offset,(byte)offset);
            Add(pointer.Bank,pointer.Offset+1,(byte)((offset+0x4000)>>8));
        }
        for(int i=0;i<bytes.Length;i++) Add(stream.Bank,offset+i,bytes[i]);
        return edits.AsReadOnly();

        void Add(int bank,int at,byte value)
        {
            byte before=reader.ReadByte(bank,at);
            if(before!=value) edits.Add(new(bank*BankedRomReader.BankSize+at,before,value));
        }
    }

    // Exact US v1.2 bank-tail capacity after the Angler's Tunnel door
    // routine. See pinned disassembly
    // main.asm and local revision reconciliation in TESTING.md.
    // Do not infer free storage from arbitrary runs of zero bytes.
    public static int VerifiedTail(VerifiedRom source,NativeInventory inventory,int bank)
    {
        if(source.Sha256!=inventory.SourceSha256) throw new InvalidDataException("Source mismatch.");
        if(bank!=0x1A)
            throw new InvalidDataException("No verified relocation capacity in this room bank.");
        const int start=0x3199;
        if(source.Reader.ReadByte(bank,start-3)!=0x70||
            source.Reader.ReadByte(bank,start-2)!=0xC1||source.Reader.ReadByte(bank,start-1)!=0xC9)
            throw new InvalidDataException("Final native routine boundary mismatch.");
        var span=new NativeSpan(bank,start,BankedRomReader.BankSize);
        if(inventory.Rooms.Any(r=>r.Storage?.Overlaps(span)==true||(r.Stream is null&&r.Pointer.DataBank==bank))||
            inventory.Dialogues.Any(d=>d.Storage.Overlaps(span))||
            inventory.EntityStorage.DistinctSpans.Any(s=>s.Overlaps(span))||
            source.Reader.CopyBytes(bank,start,BankedRomReader.BankSize-start).Any(b=>b!=0))
            throw new InvalidDataException("Verified room capacity is unavailable.");
        return start;
    }
}
