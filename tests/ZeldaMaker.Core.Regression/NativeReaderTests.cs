using ZeldaMaker.GameBoy;

internal static class NativeReaderTests
{
    private static bool Rejected(Action action)
    {
        try { action(); return false; }
        catch (InvalidDataException) { return true; }
    }

    public static void Run(Action<string, bool> check)
    {
        int size = BankedRomReader.BankSize;
        byte[] fixture = new byte[2 * size];
        fixture[0] = 0x20;
        fixture[1] = 0x40;
        byte[] room = [1, 2, 0x12, 0xFE, 0x83, 0x23, 0x44, 0xC2, 0x35, 0x55,
            0xE1, 2, 3, 0xFE, 5, 0xFE];
        room.CopyTo(fixture, size + 0x20);
        byte[] entities = [0x12, 0xFF, 0x34, 0x56, 0xFF];
        entities.CopyTo(fixture, size + 0x80);
        fixture[2 * size - 1] = 0xFF;
        var reader = new BankedRomReader(fixture);
        fixture[0] = 0;
        byte[] copy = reader.CopyBytes(0, 0, 2);
        copy[0] = 0;
        check("native-bank-ownership", reader.BankCount == 2 && reader.ReadUInt16(0, 0) == 0x4020);
        check("native-bank-bounds", Rejected(() => _ = new BankedRomReader(new byte[1])) &&
            Rejected(() => reader.ReadByte(-1, 0)) && Rejected(() => reader.ReadByte(2, 0)) &&
            Rejected(() => reader.ReadUInt16(0, size - 1)) &&
            Rejected(() => reader.CopyBytes(0, 0, int.MaxValue)) &&
            Rejected(() => reader.CopyBytes(0, -1, 1)) &&
            Rejected(() => reader.CopyBytes(0, 0, -1)) &&
            Rejected(() => reader.CopyBytes(0, int.MaxValue, 0)));
        check("native-pointer", reader.ReadPointer(0, 0, 1, 0, 1) == 0x20 &&
            reader.ResolvePointer(1, 0x7FFF) == size - 1);
        check("native-pointer-rejection", Rejected(() => reader.ResolvePointer(1, 0x3FFF)) &&
            Rejected(() => reader.ResolvePointer(1, 0x8000)) &&
            Rejected(() => reader.ResolvePointer(0, 0x4000)) &&
            Rejected(() => reader.ResolvePointer(2, 0x4000)) &&
            Rejected(() => reader.ReadPointer(0, size - 1, 1, 0, 1)) &&
            Rejected(() => reader.ReadPointer(0, 0, int.MaxValue, 0, 1)) &&
            Rejected(() => reader.ReadPointer(0, 0, 1, -1, 1)) &&
            Rejected(() => reader.ReadPointer(0, 0, 1, 1, 1)));
        var parsed = NativeStreams.ReadRoom(reader, 1, 0x20);
        var repeat = NativeStreams.ReadRoom(reader, 1, 0x20);
        check("native-room-command-framing", parsed.Animation == 1 && parsed.Floor == 2 &&
            parsed.EndExclusive == 0x20 + room.Length && parsed.Commands.Count == 4 &&
            parsed.Commands.Select(x => x.Kind).SequenceEqual(new[] { NativeCommandKind.Object,
                NativeCommandKind.HorizontalRun, NativeCommandKind.VerticalRun, NativeCommandKind.Warp }) &&
            parsed.Commands[0].Operand1 == 0xFE && parsed.Commands[3].Operand3 == 0xFE &&
            parsed.Commands[3].Length == 5);
        check("native-room-repeatable", parsed.Commands.SequenceEqual(repeat.Commands) &&
            parsed.EndExclusive == repeat.EndExclusive);
        check("native-room-malformed", Rejected(() => NativeStreams.ReadRoom(reader, 1, size - 1)) &&
            Rejected(() => NativeStreams.ReadRoom(reader, 0, size - 4)));
        byte[] truncated = new byte[size];
        truncated[size - 3] = 1;
        truncated[size - 2] = 2;
        truncated[size - 1] = 0xE1;
        check("native-warp-truncation", Rejected(() =>
            NativeStreams.ReadRoom(new BankedRomReader(truncated), 0, size - 3)));
        var entityStream = NativeStreams.ReadEntities(reader, 1, 0x80);
        check("native-entity-framing", entityStream.Entities.Count == 2 &&
            entityStream.Entities[0].TypeId == 0xFF && entityStream.EndExclusive == 0x85 &&
            NativeStreams.ReadEntities(reader, 1, size - 1).Entities.Count == 0);
        check("native-entity-malformed", Rejected(() => NativeStreams.ReadEntities(reader, 0, size - 1)) &&
            Rejected(() => NativeStreams.ReadEntities(reader, 0, 0)));
        check("native-primary-slot-boundary", Enumerable.Range(0, LadxReader.EntitySlotCount)
            .Count(LadxReader.IsPrimaryRoomSlot) == 789 && !LadxReader.IsPrimaryRoomSlot(0x2FF) &&
            !LadxReader.IsPrimaryRoomSlot(0x316) && !LadxReader.IsPrimaryRoomSlot(-1) &&
            !LadxReader.IsPrimaryRoomSlot(800));
        byte[] fake = new byte[VerifiedRom.Size];
        fake[0x148] = 5;
        fake[0x14C] = 2;
        int sum = 0;
        for (int i = 0x134; i <= 0x14C; i++) sum = (sum - fake[i] - 1) & 0xFF;
        fake[0x14D] = (byte)sum;
        check("native-identity-rejects-impostor", Rejected(() => VerifiedRom.Verify(fake)) &&
            Rejected(() => VerifiedRom.Verify(new byte[VerifiedRom.Size - 1])) &&
            Rejected(() => VerifiedRom.Verify(new byte[VerifiedRom.Size + 1])));
        fake[0x14C] = 1;
        check("native-identity-rejects-revision", Rejected(() => VerifiedRom.Verify(fake)));
        fake[0x14C] = 2;
        fake[0x14D] ^= 1;
        check("native-identity-rejects-header", Rejected(() => VerifiedRom.Verify(fake)));
    }

    public static int LocalProbe(string path)
    {
        try
        {
            var rom = VerifiedRom.Open(path);
            Console.WriteLine("PASS exact-rom-identity");
            var reader = new LadxReader(rom);
            var counts = new int[4];
            var total = new int[4];
            var nonWarp = new int[4];
            var warps = new int[4];
            int entities = 0;
            var ids = new HashSet<byte>();
            for (int slot = 0; slot < LadxReader.EntitySlotCount; slot++)
            {
                var a = reader.ReadEntitySlot(slot);
                var b = reader.ReadEntitySlot(slot);
                if (a.Start != b.Start || a.EndExclusive != b.EndExclusive ||
                    !a.Entities.SequenceEqual(b.Entities))
                    throw new InvalidOperationException("Entity read was not deterministic.");
                entities += a.Entities.Count;
                foreach (var e in a.Entities) ids.Add(e.TypeId);
                if (!LadxReader.IsPrimaryRoomSlot(slot)) continue;
                var first = reader.ReadPrimaryRoom(slot);
                var second = reader.ReadPrimaryRoom(slot);
                if (first.Bank != second.Bank || first.Start != second.Start ||
                    first.EndExclusive != second.EndExclusive || first.Animation != second.Animation ||
                    first.Floor != second.Floor || !first.Commands.SequenceEqual(second.Commands))
                    throw new InvalidOperationException("Room read was not deterministic.");
                int group = slot >> 8;
                counts[group]++;
                total[group] += first.Commands.Count;
                int w = first.Commands.Count(c => c.Kind == NativeCommandKind.Warp);
                warps[group] += w;
                nonWarp[group] += first.Commands.Count - w;
            }
            Console.WriteLine("primary rooms: " + string.Join(", ", counts));
            Console.WriteLine("all room commands: " + string.Join(", ", total));
            Console.WriteLine("non-warp object commands: " + string.Join(", ", nonWarp));
            Console.WriteLine("warp commands: " + string.Join(", ", warps));
            Console.WriteLine($"entity slots: {LadxReader.EntitySlotCount}; placements: {entities}; IDs: {ids.Count}");
            int[] reference = [6401, 5710, 6269, 359];
            string convention = total.SequenceEqual(reference) ? "all commands" :
                nonWarp.SequenceEqual(reference) ? "non-warp commands" : "unmatched";
            if (!counts.SequenceEqual(new[] { 256, 256, 255, 22 }) ||
                !warps.SequenceEqual(new[] { 114, 112, 163, 2 }) ||
                convention == "unmatched" || entities != 1752 || ids.Count != 211)
                throw new InvalidOperationException("Primary structural baseline mismatch.");
            Console.WriteLine("PASS primary-baseline (reference object count convention: " + convention + ")");
            Console.WriteLine("PASS entity-baseline");
            Console.WriteLine("PASS deterministic-read");
            // Deliberate in-memory mutation only; never write a modified ROM.
            byte[] changed = new byte[VerifiedRom.Size];
            for (int bank = 0; bank < rom.Reader.BankCount; bank++)
                rom.Reader.CopyBytes(bank, 0, BankedRomReader.BankSize).CopyTo(changed, bank * BankedRomReader.BankSize);
            changed[0x200] ^= 1;
            if (!Rejected(() => VerifiedRom.Verify(changed)))
                throw new InvalidOperationException("Modified image was accepted.");
            Console.WriteLine("PASS modified-image-rejected");
            if (VerifiedRom.Open(path).Sha256 != rom.Sha256)
                throw new InvalidOperationException("Source identity changed.");
            Console.WriteLine("PASS source-preserved");
            Console.WriteLine("PASS_LOCAL_ROM");
            return 0;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            // Do not echo the path or exception message from filesystem operations.
            Console.WriteLine("FAIL local-rom-probe (" + ex.GetType().Name + ")");
            return 1;
        }
    }
}
