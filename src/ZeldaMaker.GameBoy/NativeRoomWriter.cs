namespace ZeldaMaker.GameBoy;

// Preserve untouched native commands byte-for-byte and in original order.
// Only an affected ordinary run is split; no global recompression.
public static class NativeRoomWriter
{
    public static byte[] Rewrite(BankedRomReader reader,NativeRoomStream stream,IReadOnlyList<NativeCellPlan> plans)
    {
        var byOperand=plans.ToLookup(p=>p.StreamOffset);
        var bytes=new List<byte>{stream.Animation,stream.Floor};
        int used=0;
        foreach(var command in stream.Commands)
        {
            int operand=stream.Bank*BankedRomReader.BankSize+command.Offset+command.Length-1;
            var changes=byOperand[operand].ToArray();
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
        if(used!=plans.Count) throw new InvalidDataException("Unmatched native cell plan.");
        bytes.Add(0xFE);
        return bytes.ToArray();
    }

    // Exact US v1.2 bank-tail capacity, after the final DX dialogue and
    // Angler's Tunnel door routine respectively. See pinned disassembly
    // main.asm and local revision reconciliation in TESTING.md.
    // Do not infer free storage from arbitrary runs of zero bytes.
    public static int VerifiedTail(VerifiedRom source,NativeInventory inventory,int bank)
    {
        if(source.Sha256!=inventory.SourceSha256) throw new InvalidDataException("Source mismatch.");
        int start=bank switch {0x09=>0x3FB7,0x1A=>0x3199,
            _=>throw new InvalidDataException("No verified relocation capacity in this bank.")};
        if(bank==0x09 && !inventory.Dialogues.Any(d=>d.Storage.Bank==bank&&d.Storage.EndExclusive==start))
            throw new InvalidDataException("DX dialogue boundary mismatch.");
        if(bank==0x1A && (source.Reader.ReadByte(bank,start-3)!=0x70||
            source.Reader.ReadByte(bank,start-2)!=0xC1||source.Reader.ReadByte(bank,start-1)!=0xC9))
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
