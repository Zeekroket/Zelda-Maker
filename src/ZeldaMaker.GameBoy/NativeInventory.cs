namespace ZeldaMaker.GameBoy;

// Independent read-only structural inventory. The exact ROM identity is the
// root of every native reference; no asset equivalence or runtime role inferred.
public sealed record NativeInventory(string Profile, string SourceSha256, int SchemaVersion,
    IReadOnlyList<NativeSlot> Slots, IReadOnlyList<NativeRoomRecord> Rooms,
    IReadOnlyList<NativeObjectBinding> Objects, IReadOnlyList<NativeWarp> Warps,
    NativeStorageAudit RoomStorage, NativeStorageAudit EntityStorage,
    IReadOnlyList<NativeLayout> Layouts, IReadOnlyList<NativeEvent> Events,
    IReadOnlyList<NativeHandler> Handlers, IReadOnlyList<NativeDialogue> Dialogues,
    IReadOnlyList<NativeOverworld> Overworld, IReadOnlyList<NativeGap> Gaps)
{
    public static NativeInventory Read(VerifiedRom rom)
    {
        ArgumentNullException.ThrowIfNull(rom);
        var raw = new NativeDomainReader(rom.Reader);
        var reader = new LadxReader(rom);
        var slots = new List<NativeSlot>();
        var rooms = new List<NativeRoomRecord>();
        var objects = new List<NativeObjectBinding>();
        var warps = new List<NativeWarp>();
        var overworld = new List<NativeOverworld>();
        for (int slot = 0; slot < LadxReader.EntitySlotCount; slot++)
        {
            var room = raw.ReadSlotRoom(slot);
            rooms.Add(room);
            var entities = reader.ReadEntitySlot(slot);
            slots.Add(new(slot, room, raw.Pointer(0x16, slot * 2, 0x16), entities,
                raw.ReadReward(slot), raw.ReadSprites(slot)));
            if (slot < 256)
                overworld.Add(raw.ReadOverworld(slot, room.Stream!.Animation));
        }
        rooms.AddRange(raw.ReadAlternates());
        var roomUses = new List<NativeStorageUse>();
        foreach (var room in rooms.Where(x => x.Evidence != RoomEvidence.Unresolved))
        {
            var stream = room.Stream ?? throw new InvalidDataException("Missing parsed candidate.");
            roomUses.Add(new(new(NativeDomain.Room, room.Slot, room.Id.Variant), room.Storage!));
            for (int index = 0; index < stream.Commands.Count; index++)
            {
                var command = stream.Commands[index];
                if (command.Kind == NativeCommandKind.Warp)
                {
                    int kind = command.Opcode & 0x0F;
                    warps.Add(new(new(NativeDomain.Warp, room.Slot, room.Id.Variant, index),
                        room.Slot, command, NativeModelRules.WarpTarget(kind, command.Operand1, command.Operand2),
                        command.Operand1, kind, command.Operand3, command.Operand4));
                }
                else objects.Add(new(new(NativeDomain.Object, room.Slot, room.Id.Variant, index),
                    NativeModelRules.ObjectId(room.Group, command), command));
            }
        }
        var entityUses = slots.Select(s => new NativeStorageUse(new(NativeDomain.Entity, s.Slot, "slot"),
            new(s.Entities.Bank, s.Entities.Start, s.Entities.EndExclusive)));
        return new(LinkAwakeningDxProfile.Id, rom.Sha256, 1, slots.AsReadOnly(), rooms.AsReadOnly(),
            objects.AsReadOnly(), warps.AsReadOnly(), NativeModelRules.Audit(roomUses),
            NativeModelRules.Audit(entityUses), Enumerable.Range(0, 13).Select(raw.ReadLayout).ToList().AsReadOnly(),
            Enumerable.Range(256, 544).Select(raw.ReadEvent).ToList().AsReadOnly(),
            Enumerable.Range(0, 251).Select(raw.ReadHandler).ToList().AsReadOnly(),
            Enumerable.Range(0, 688).Select(raw.ReadDialogue).ToList().AsReadOnly(),
            overworld.AsReadOnly(),
            Array.AsReadOnly(new NativeGap[]
            {
                new("Room variants", "Runtime selection and eleven unresolved/reserved slot roles not established.", "#14: contextual runtime evidence"),
                new("Storage", "Aliases and spans do not establish free space or safe relocation.", "WP-09: native capacity and preservation"),
                new("Maps and warps", "Zero cells, return paths, side-view and script conditions unresolved.", "#14: transition and gameplay verification"),
                new("Objects and graphics", "Raw context, IDs and commands are not semantic footprints or authentic appearances.", "WP-04/WP-05: context and rendering"),
                new("Entities", "Disabled null handlers identified; other runtime/placeable roles and spawn paths unresolved.", "#14: handler/call-site classification"),
                new("Rewards and events", "Codes are not chest counts, acquisition paths or progression semantics.", "#14: state graph and gameplay"),
                new("Dialogue", "Bounded terminators do not establish full grammar, caller graph or storage capacity.", "#14: dialogue grammar and call sites"),
                new("Audio", "Native music/SFX denominator not established.", "#14: audio discovery"),
                new("Persistence and ending", "Native state, save semantics and complete ending path unresolved.", "#14: state and gameplay evidence")
            }));
    }
}

// Bounded domain reads from a byte snapshot. This lower-level parser accepts
// synthetic banks for tests; only NativeInventory.Read establishes ROM identity.
// Numeric locations follow the pinned research references in ROM-INVENTORY.md.
public sealed class NativeDomainReader(BankedRomReader reader)
{
    public NativePointer Pointer(int bank, int offset, int dataBank) =>
        new(new(bank, offset), dataBank, reader.ReadUInt16(bank, offset));

    private NativeRoomStream Parse(NativePointer pointer) =>
        NativeStreams.ReadRoom(reader, pointer.DataBank, reader.ResolvePointer(pointer.DataBank, pointer.Address));

    public NativeRoomRecord ReadSlotRoom(int slot)
    {
        var group = NativeModelRules.GroupOf(slot);
        int index = slot & 0xFF;
        var pointer = slot switch
        {
            < 0x080 => Pointer(0x09, index * 2, 0x09),
            < 0x100 => Pointer(0x09, index * 2, 0x1A),
            < 0x200 => Pointer(0x0A, index * 2, 0x0A),
            < 0x300 => Pointer(0x0B, index * 2, 0x0B),
            _ => Pointer(0x0A, 0x3B77 + index * 2, 0x0A)
        };
        var evidence = LadxReader.IsPrimaryRoomSlot(slot) ? RoomEvidence.Primary : RoomEvidence.Unresolved;
        NativeRoomStream? stream;
        string? reason = null;
        if (evidence == RoomEvidence.Primary) stream = Parse(pointer);
        else
        {
            // Retain original pointer and any bounded candidate span, never a playable room.
            try { stream = Parse(pointer); }
            catch (InvalidDataException) { stream = null; }
            reason = stream is null ? "Pointer or stream not bounded." :
                "Outside reference-defined primary set; role unverified.";
        }
        return new(slot, NativeModelRules.RoomIdentity(slot, evidence), group, evidence, pointer, stream, reason);
    }

    public IReadOnlyList<NativeRoomRecord> ReadAlternates()
    {
        // US v1.2 operand locations, locally reconciled against all seven alternate candidates.
        // Numeric metadata only; the original instruction guard remains required.
        (int Slot, int Operand, int Bank)[] locations =
        [
            (0x06, 0x31F4, 0x09), (0x0E, 0x31C4, 0x09),
            (0x1B, 0x3204, 0x09), (0x2B, 0x3214, 0x09),
            (0x79, 0x31E4, 0x09), (0x8C, 0x31D4, 0x1A),
            (0x1F5, 0x3198, 0x0A)
        ];
        var result = new List<NativeRoomRecord>();
        foreach (var (slot, operand, bank) in locations)
        {
            if (reader.ReadByte(0, operand - 1) != 0x01)
                throw new InvalidDataException("Alternate pointer operand instruction mismatch.");
            var pointer = Pointer(0, operand, bank);
            result.Add(new(slot, NativeModelRules.RoomIdentity(slot, RoomEvidence.AlternateCandidate),
                NativeModelRules.GroupOf(slot), RoomEvidence.AlternateCandidate, pointer, Parse(pointer),
                "Runtime selection and association not fully verified."));
        }
        return result.AsReadOnly();
    }

    public NativeReward ReadReward(int slot)
    {
        _ = NativeModelRules.GroupOf(slot);
        int offset = 0x560 + slot;
        return new(slot, new(0x14, offset), reader.ReadByte(0x14, offset));
    }

    public NativeEvent ReadEvent(int slot)
    {
        if (slot < 256 || slot >= 800) throw new InvalidDataException("Invalid indoor event slot.");
        int offset = slot - 256;
        return new(slot, new(0x14, offset), reader.ReadByte(0x14, offset));
    }

    public NativeLayout ReadLayout(int layout)
    {
        var context = NativeModelRules.MapContext(layout);
        int offset = 0x220 + layout * 64;
        var cells = reader.CopyBytes(0x14, offset, 64).Select((b, i) =>
            new NativeMapCell(i % 8, i / 8, b, NativeModelRules.LayoutTarget(context, b))).ToList();
        return new(context, new(0x14, offset, offset + 64), cells.AsReadOnly());
    }

    public NativeHandler ReadHandler(int id)
    {
        if (id < 0 || id >= 251) throw new InvalidDataException("Invalid entity handler ID.");
        int dispatch = id * 3, init = 0x322 + id * 2;
        ushort address = reader.ReadUInt16(0x20, dispatch);
        byte bank = reader.ReadByte(0x20, dispatch + 2);
        ushort initializer = reader.ReadUInt16(0x20, init);
        if ((address != 0 || bank != 0) && (bank == 0 || bank >= reader.BankCount ||
            address < 0x4000 || address >= 0x8000))
            throw new InvalidDataException("Invalid entity handler address.");
        if (initializer == 0 || initializer >= 0x8000)
            throw new InvalidDataException("Invalid entity initializer address.");
        return new(id, new(0x20, dispatch), bank, address, new(0x20, init), initializer);
    }

    public NativeDialogue ReadDialogue(int id)
    {
        if (id < 0 || id >= 688) throw new InvalidDataException("Invalid dialogue ID.");
        int bankOffset = 0x741 + id;
        byte flags = reader.ReadByte(0x1C, bankOffset);
        var pointer = Pointer(0x1C, 1 + id * 2, flags & 0x3F);
        int start = reader.ResolvePointer(pointer.DataBank, pointer.Address);
        int cursor = start;
        while (true)
        {
            byte value = reader.ReadByte(pointer.DataBank, cursor++);
            if (value is 0xFE or 0xFF)
                return new(id, new(0x1C, bankOffset), pointer, flags,
                    new(pointer.DataBank, start, cursor), value);
        }
    }

    public NativeSpriteBinding ReadSprites(int slot)
    {
        _ = NativeModelRules.GroupOf(slot);
        // Exact US v1.2 native loader operands, locally verified.
        int index = 0x30DB + slot;
        int baseOffset = slot < 256 ? 0x33FB : 0x3643;
        int offset = baseOffset + reader.ReadByte(0x20, index) * 4;
        byte[] bytes = reader.CopyBytes(0x20, offset, 4);
        return new(new(0x20, index), new(0x20, offset, offset + 4),
            new(bytes[0], bytes[1], bytes[2], bytes[3]));
    }

    public NativeOverworld ReadOverworld(int slot, byte animation)
    {
        if (slot < 0 || slot >= 256) throw new InvalidDataException("Invalid overworld slot.");
        int bank = slot < 0xCC ? 0x26 : 0x27;
        int offset = (slot < 0xCC ? slot : slot - 0xCC) * 80;
        // Native 64-entry table groups adjacent 2x2 rooms. Keep the nominal
        // structural context separate from the room-07 loader exception.
        int tilesetIndex = ((slot & 0xE0) >> 2) | ((slot & 0x0E) >> 1);
        var context = new BackgroundContext(reader.ReadByte(0x20, 0x2E7B + tilesetIndex),
            animation, reader.ReadByte(0x21, 0x2EF + slot),
            reader.ReadByte(0x1A, 0x2476 + slot), reader.ReadUInt16(0x1A, 0x1E76 + slot * 2));
        BackgroundContext? special = slot == 0x07
            ? context with { Tileset = reader.ReadByte(0x20, 0x2E7B + 4) }
            : null;
        return new(slot, new(bank, offset, offset + 80),
            Array.AsReadOnly(reader.CopyBytes(bank, offset, 80)), context, special);
    }
}
