using ZeldaMaker.Core;

namespace ZeldaMaker.GameBoy;

public sealed record NativeByteEdit(int Offset,byte Before,byte After);
public sealed record NativeBuildResult(byte[] Rom,byte[] Ips,int EditedCells,int ChangedBytes);
public sealed record NativeCellPlan(int StreamOffset,int OverlayOffset,byte Before,byte After,int RunIndex=-1);
public sealed record NativePlacementPlan(NativeCellPlan? Cell,NativeTreePlacement? Tree,
    IReadOnlyList<NativeByteEdit> OverlayEdits);

// Guarded ordinary-cell substitution, including cells within native runs. This is a development
// candidate, not full placement, collision, capacity or gameplay acceptance.
public static class NativeCellReplacement
{
    // Native loader special cases with state, warp or chest side effects.
    // These are exclusions for this generic writer, not a catalog allowlist.
    internal static bool Ordinary(byte id) => id<0xF5 && id is not
        (0xE9 or 0x5E or 0x91 or 0xDC or 0xD8 or 0xD9 or 0xDA or 0xDB or
         0xC2 or 0xBA or 0xD3 or 0xE1 or 0xCB or 0x61 or 0xC6 or 0xC5 or
         0xE2 or 0xE3 or 0xA0 or 0xA1);

    public static NativeCellPlan? Plan(NativeRoomRecord room,NativeOverworld overlay,
        NativeFootprintEvidence evidence,Cell anchor,byte replacement,
        Func<byte,byte> physics,bool storageExclusive,IReadOnlyList<NativeEntity> entities)
    {
        if(room.Group!=NativeRoomGroup.Overworld||room.Stream is null||
            room.Slot!=overlay.Slot||!storageExclusive||anchor.X>=10||anchor.Y>=8)
            throw new InvalidDataException("Room storage or target is not a verified exclusive native context.");
        int index=anchor.Y*10+anchor.X;
        byte before=overlay.Overlay[index];
        if(before==replacement) return null;
        if(!Ordinary(before)||!Ordinary(replacement))
            throw new InvalidDataException("This overlay ID has no supported ordinary native single-cell editing rule (stateful, macro-range or entrance ID).");
        byte oldPhysics=physics(before),newPhysics=physics(replacement);
        if(oldPhysics!=newPhysics||oldPhysics is not(0 or 1))
            throw new InvalidDataException("Only matching ordinary ground/solid physics is supported by this initial native writer.");
        if(entities.Any(e=>e.Position==(anchor.Y*16+anchor.X)))
            throw new InvalidDataException("Target contains an original entity placement.");
        // Unresolved/outside footprints are not silently dropped. Any empty
        // footprint might affect ownership; known cells remain candidates.
        if(evidence.Commands.Any(c=>c.Cells.Count==0))
            throw new InvalidDataException("Room contains an unresolved object footprint.");
        var owners=evidence.At(anchor.X,anchor.Y);
        bool Unique(NativeCommandFootprint c,byte id) =>
            OrdinaryBinding(c,id) && c.Cells.All(p=>evidence.At(p.X,p.Y).Count==1);
        if(owners.Count!=1 || !Unique(owners[0],before))
            throw new InvalidDataException("Target has no unique matching ordinary native command.");
        if(!evidence.Commands.Any(c=>Unique(c,replacement)))
            throw new InvalidDataException("Replacement has no independent ordinary binding in this room.");
        var command=owners[0].Binding.Command;
        if(command.Offset<room.Stream.Start+2||command.Offset+command.Length>=room.Stream.EndExclusive)
            throw new InvalidDataException("Native command is outside the verified stream.");
        int runIndex=command.Kind==NativeCommandKind.Object?-1:
            owners[0].Cells.ToList().FindIndex(c=>c.X==anchor.X&&c.Y==anchor.Y);
        return new(room.Stream.Bank*BankedRomReader.BankSize+command.Offset+command.Length-1,
            overlay.OverlayStorage.Bank*BankedRomReader.BankSize+overlay.OverlayStorage.Start+index,
            before,replacement,runIndex);
    }

    private static bool OrdinaryBinding(NativeCommandFootprint candidate,byte id)
    {
        if(candidate.Binding.Id.Value!=id||!candidate.CompleteMatch||!Ordinary(id)) return false;
        var command=candidate.Binding.Command;
        return command.Kind switch
        {
            NativeCommandKind.Object=>command.Length==2&&command.Operand1==id&&candidate.Cells.Count==1,
            NativeCommandKind.HorizontalRun or NativeCommandKind.VerticalRun=>
                command.Length==3&&command.Operand2==id&&candidate.Cells.Count==(command.Opcode&15),
            _=>false
        };
    }
}

public static class NativeRomBuild
{
    public static NativeBuildResult Build(VerifiedRom source,LadxOverworldRenderer renderer,
        OverworldAssetCatalog catalog,WorkspaceProject project)
    {
        ArgumentNullException.ThrowIfNull(source);
        if(source.Sha256!=renderer.Inventory.SourceSha256||source.Sha256!=project.SourceIdentity)
            throw new InvalidDataException("Project and renderer do not match exact original ROM.");
        var original=Enumerable.Range(0,source.Reader.BankCount)
            .SelectMany(bank=>source.Reader.CopyBytes(bank,0,BankedRomReader.BankSize)).ToArray();
        var plan=PlanEdits(source,renderer,catalog,project.Session.State.Placements.Values);
        var result=Apply(original,plan.Edits,plan.Cells);
        var candidateReader=new BankedRomReader(result.Rom);
        foreach(var room in plan.Rooms)
        {
            var stream=NativeStreams.ReadRoom(candidateReader,room.Record.Stream!.Bank,room.Offset);
            var pointer=room.Record.Pointer.Location;
            if(stream.EndExclusive!=room.Offset+room.Bytes.Length||
                stream.Animation!=room.Record.Stream.Animation||stream.Floor!=room.Record.Stream.Floor||
                !candidateReader.CopyBytes(stream.Bank,room.Offset,room.Bytes.Length).SequenceEqual(room.Bytes)||
                candidateReader.ReadUInt16(pointer.Bank,pointer.Offset)!=0x4000+room.Offset)
                throw new InvalidDataException("Native room round-trip failed.");
        }
        foreach(var edit in plan.Edits)
            if(result.Rom[edit.Offset]!=edit.After)
                throw new InvalidDataException("Native edit round-trip failed.");
        return result;
    }

    private sealed record RoomWrite(NativeRoomRecord Record,int Offset,byte[] Bytes);
    private sealed record BuildPlan(List<NativeByteEdit> Edits,List<RoomWrite> Rooms,int Cells);

    public static void ValidatePlacements(VerifiedRom source,LadxOverworldRenderer renderer,
        OverworldAssetCatalog catalog,IEnumerable<Placement> placements) =>
        _=PlanEdits(source,renderer,catalog,placements);

    private static BuildPlan PlanEdits(VerifiedRom source,LadxOverworldRenderer renderer,
        OverworldAssetCatalog catalog,IEnumerable<Placement> placements)
    {
        var edits=new List<NativeByteEdit>();
        var rooms=new List<RoomWrite>();
        int cells=0;
        var tails=new Dictionary<int,int>();
        foreach(var group in placements.GroupBy(p=>p.Room).OrderBy(g=>g.Key.Room)
            .ThenBy(g=>g.Key.Variant,StringComparer.Ordinal))
        {
            var plans=new List<NativePlacementPlan>();
            foreach(var p in group.OrderBy(p=>p.Anchor.Y).ThenBy(p=>p.Anchor.X))
            {
                try
                {
                    var plan=PlanPlacement(source,renderer,catalog,p.Room,p.Asset,p.Anchor);
                    if(plan is not null) plans.Add(plan);
                }
                catch(InvalidDataException ex)
                {
                    throw new InvalidDataException($"Room {p.Room.Room:X2}, cell {p.Anchor.X},{p.Anchor.Y}: {ex.Message}",ex);
                }
            }
            if(plans.Count==0) continue;
            var overlayEdits=plans.SelectMany(p=>p.OverlayEdits).ToArray();
            if(overlayEdits.Select(p=>p.Offset).Distinct().Count()!=overlayEdits.Length)
                throw new InvalidDataException("Multiple edits target the same original cell.");
            var record=renderer.Inventory.Rooms.Single(r=>r.Id==group.Key);
            var stream=record.Stream!;
            foreach(var plan in plans.Where(p=>p.Tree?.RemovedCommandOffset is not null))
            {
                var tree=plan.Tree!;
                var command=stream.Commands.Single(x=>x.Offset==tree.RemovedCommandOffset);
                var member=NativeTreePlacement.CommandMembers(command).Single(m=>
                    NativeTreePlacement.EncodedPosition(m.Start)==tree.Position);
                var area=member.VisibleCells.Select(c=>c.Y*10+c.X).ToHashSet();
                int overlayBase=renderer.Inventory.Overworld[record.Slot].OverlayStorage.Bank*BankedRomReader.BankSize+
                    renderer.Inventory.Overworld[record.Slot].OverlayStorage.Start;
                foreach(var other in plans.Where(p=>!ReferenceEquals(p,plan)))
                {
                    if(other.OverlayEdits.Any(e=>area.Contains(e.Offset-overlayBase)))
                        throw new InvalidDataException("Interacting native edits require a combined room reconstruction.");
                    if(other.Tree?.RemovedCommandOffset is int otherOffset)
                    {
                        var otherCommand=stream.Commands.Single(x=>x.Offset==otherOffset);
                        var otherMember=NativeTreePlacement.CommandMembers(otherCommand).Single(m=>
                            NativeTreePlacement.EncodedPosition(m.Start)==other.Tree.Position);
                        if(otherMember.VisibleCells.Any(c=>area.Contains(c.Y*10+c.X)))
                            throw new InvalidDataException("Interacting native edits require a combined room reconstruction.");
                    }
                }
            }
            var bytes=NativeRoomWriter.Rewrite(source.Reader,stream,
                plans.Where(p=>p.Cell is not null).Select(p=>p.Cell!).ToArray(),
                plans.Where(p=>p.Tree is not null).Select(p=>p.Tree!).ToArray());
            int offset=stream.Start;
            if(bytes.Length>stream.EndExclusive-stream.Start)
            {
                if(!tails.TryGetValue(stream.Bank,out offset))
                    offset=NativeRoomWriter.VerifiedTail(source,renderer.Inventory,stream.Bank);
                if(bytes.Length>BankedRomReader.BankSize-offset)
                    throw new InvalidDataException($"Room {record.Slot:X2}: insufficient verified room storage.");
                tails[stream.Bank]=offset+bytes.Length;
            }
            edits.AddRange(NativeRoomWriter.StorageEdits(source.Reader,record,offset,bytes));
            edits.AddRange(overlayEdits);
            rooms.Add(new(record,offset,bytes));
            cells+=overlayEdits.Length;
        }
        if(edits.Select(e=>e.Offset).Distinct().Count()!=edits.Count)
            throw new InvalidDataException("Native edit storage overlaps.");
        return new(edits,rooms,cells);

    }

    // Shared read-only placement assessment used by UI and builder.
    // A non-null plan means supported by this limited writer, not gameplay-qualified.
    public static NativePlacementPlan? PlanPlacement(VerifiedRom source,LadxOverworldRenderer renderer,
        OverworldAssetCatalog catalog,RoomId roomId,AssetId assetId,Cell anchor)
    {
        if(source.Sha256!=renderer.Inventory.SourceSha256)
            throw new InvalidDataException("Renderer does not match exact original ROM.");
        if(roomId.Map!="overworld"||(uint)roomId.Room>=256||
            roomId.Variant is not("primary" or "alternate-candidate"))
            throw new InvalidDataException("Unsupported native room identity.");
        var context=new AssetRoomContext(roomId.Room,roomId.Variant=="alternate-candidate");
        var room=renderer.Inventory.Rooms.Single(r=>r.Id==roomId);
        var overlay=context.Alternate?renderer.AlternateRooms.Single(a=>a.Room.Slot==context.Slot).Room:
            renderer.Inventory.Overworld[context.Slot];
        var storage=room.Storage??throw new InvalidDataException("Missing native storage.");
        // Include unresolved bounded room records and entity storage, not
        // just primary room aliases. Never write shared storage in place.
        bool exclusive=!renderer.Inventory.Rooms.Any(r=>r.Id!=room.Id&&
            (r.Storage?.Overlaps(storage)==true||
             (r.Stream is null&&r.Pointer.DataBank==storage.Bank)))&&
            !renderer.Inventory.EntityStorage.DistinctSpans.Any(s=>s.Overlaps(storage));
        var evidence=NativeFootprintEvidence.Read(renderer,context);
        var entities=renderer.Inventory.Slots[context.Slot].Entities.Entities;
        byte Physics(byte id)=>NativeOverworldPhysics.Read(source,id);
        if(assetId==NativeTreePlacement.RemovalAsset)
        {
            var removal=NativeTreePlacement.PlanRemoval(room,overlay,evidence,
                renderer.Macros.Single(m=>m.Id==0xF5),anchor,Physics,exclusive,entities,
                renderer.Inventory.Warps.Where(w=>w.CandidateSlot==room.Slot).ToArray());
            // Check the revision-specific post-load padding whenever any
            // member of the affected command touches the native border.
            var removedCommand=room.Stream!.Commands.Single(c=>c.Offset==removal.RemovedCommandOffset);
            if(NativeTreePlacement.CommandMembers(removedCommand).Any(m=>m.VisibleCells.Count!=4))
                NativeTreePlacement.VerifyPaddedBorder(source.Reader);
            foreach(int page in new[]{0,0x40,0x80,0xC0})
                if(catalog.RemovalAppearance(context,page,anchor) is null)
                    throw new InvalidDataException("Reconstructed object graphics are unresolved.");
            return new(null,removal,removal.OverlayEdits);
        }
        var asset=catalog.Assets.SingleOrDefault(a=>a.Id==assetId)
            ??throw new InvalidDataException("Unknown logical asset.");
        if(!asset.ObservedIn(context)||catalog.Preview(asset,context,0).Frame is null)
            throw new InvalidDataException("Asset has no resolved graphic in this room.");
        if(asset.Macro is not null)
        {
            var tree=NativeTreePlacement.Plan(room,overlay,evidence,asset.Macro,anchor,Physics,exclusive,
                entities,renderer.Inventory.Warps.Where(w=>w.CandidateSlot==room.Slot).ToArray());
            return new(null,tree,tree.OverlayEdits);
        }
        if(AssetFootprint.Cells(asset).Count!=1)
            throw new InvalidDataException("Asset has no supported ordinary cell binding.");
        var cell=NativeCellReplacement.Plan(room,overlay,evidence,anchor,asset.NativeId,Physics,exclusive,entities);
        return cell is null?null:new(cell,null,new[]{new NativeByteEdit(cell.OverlayOffset,cell.Before,cell.After)});
    }

    // Lower-level synthetic-testable byte transaction. Header and ROM size
    // are not changed; global checksum updates only for a changed image.
    public static NativeBuildResult Apply(ReadOnlySpan<byte> original,IEnumerable<NativeByteEdit> changes,int editedCells)
    {
        if(original.Length!=VerifiedRom.Size) throw new InvalidDataException("Expected 1 MiB source.");
        var next=original.ToArray();
        var seen=new HashSet<int>();
        foreach(var edit in changes.OrderBy(e=>e.Offset))
        {
            if(edit.Offset<0x150||edit.Offset>=next.Length||!seen.Add(edit.Offset)||
                next[edit.Offset]!=edit.Before)
                throw new InvalidDataException("Native edit overlaps, is outside permitted storage, or has stale source bytes.");
            next[edit.Offset]=edit.After;
        }
        if(!original.SequenceEqual(next))
        {
            ushort sum=GlobalChecksum(next);
            next[0x14E]=(byte)(sum>>8);next[0x14F]=(byte)sum;
        }
        int changed=0;
        for(int i=0;i<next.Length;i++) if(next[i]!=original[i]) changed++;
        var ips=NativeIps.Create(original,next);
        if(!NativeIps.Apply(original,ips).AsSpan().SequenceEqual(next))
            throw new InvalidDataException("IPS round-trip failed.");
        return new(next,ips,editedCells,changed);
    }

    public static ushort GlobalChecksum(ReadOnlySpan<byte> rom)
    {
        if(rom.Length!=VerifiedRom.Size) throw new InvalidDataException("Expected 1 MiB ROM.");
        uint sum=0;
        for(int i=0;i<rom.Length;i++) if(i is not(0x14E or 0x14F)) sum+=rom[i];
        return (ushort)sum;
    }
}

public static class NativeIps
{
    // Deterministic literal records, no resize/RLE. Our supported 1 MiB
    // source never reaches the IPS EOF marker's numeric offset.
    public static byte[] Create(ReadOnlySpan<byte> source,ReadOnlySpan<byte> target)
    {
        if(source.Length!=VerifiedRom.Size||target.Length!=source.Length)
            throw new InvalidDataException("IPS requires matching supported ROM lengths.");
        using var output=new MemoryStream();
        output.Write("PATCH"u8);
        for(int i=0;i<source.Length;)
        {
            if(source[i]==target[i]) {i++;continue;}
            int start=i++;
            while(i<source.Length&&source[i]!=target[i]&&i-start<65535) i++;
            int length=i-start;
            output.WriteByte((byte)(start>>16));output.WriteByte((byte)(start>>8));output.WriteByte((byte)start);
            output.WriteByte((byte)(length>>8));output.WriteByte((byte)length);
            output.Write(target.Slice(start,length));
        }
        output.Write("EOF"u8);
        return output.ToArray();
    }

    public static byte[] Apply(ReadOnlySpan<byte> source,ReadOnlySpan<byte> patch)
    {
        if(source.Length!=VerifiedRom.Size||patch.Length<8||!patch[..5].SequenceEqual("PATCH"u8))
            throw new InvalidDataException("Malformed IPS header.");
        var output=source.ToArray();
        int cursor=5,end=0;
        while(true)
        {
            if(patch.Length-cursor<3) throw new InvalidDataException("Truncated IPS.");
            if(patch.Slice(cursor,3).SequenceEqual("EOF"u8))
            {
                if(cursor+3!=patch.Length) throw new InvalidDataException("Unsupported trailing IPS data.");
                return output;
            }
            if(patch.Length-cursor<5) throw new InvalidDataException("Truncated IPS record.");
            int offset=(patch[cursor]<<16)|(patch[cursor+1]<<8)|patch[cursor+2];
            int length=(patch[cursor+3]<<8)|patch[cursor+4];cursor+=5;
            if(length==0||offset<end||offset>output.Length-length||patch.Length-cursor<length)
                throw new InvalidDataException("Unsupported, overlapping or out-of-range IPS record.");
            patch.Slice(cursor,length).CopyTo(output.AsSpan(offset,length));
            cursor+=length;end=offset+length;
        }
    }
}
