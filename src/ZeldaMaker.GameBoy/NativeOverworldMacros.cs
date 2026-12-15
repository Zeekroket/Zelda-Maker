namespace ZeldaMaker.GameBoy;

// Native graphic footprint definitions, not placement or collision rules.
// Candidate order preserves the branch alternatives; it does not select a
// runtime state. No game graphics or macro tile tables are embedded.
public enum NativeMacroContextRule { Fixed, UnderlyingObjects, RoomStatus }
public sealed record NativeMacroCell(int X, int Y, IReadOnlyList<byte> MetatileCandidates);
public sealed record NativeOverworldMacro(byte Id, NativeAddress Handler,
    NativeMacroContextRule ContextRule, int? RunStride,
    IReadOnlyList<NativeMacroCell> Cells);

public static class NativeOverworldMacros
{
    private const int Bank = 0x24;
    private const int Dispatch = 0x358B;

    public static IReadOnlyList<NativeOverworldMacro> Read(VerifiedRom rom)
    {
        ArgumentNullException.ThrowIfNull(rom);
        return Read(rom.Reader);
    }

    // Lower-level bounded reader for synthetic fixtures. Only the VerifiedRom
    // overload establishes revision identity.
    public static IReadOnlyList<NativeOverworldMacro> Read(BankedRomReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        Require(reader.ReadByte(Bank, 0x3581) == 0x21 &&
            reader.ReadUInt16(Bank, 0x3582) == 0x758B, "macro dispatch");
        var result = new List<NativeOverworldMacro>(9);
        for (int i = 0; i < 9; i++)
        {
            byte id = (byte)(0xF5 + i);
            int handler = reader.ReadPointer(Bank, Dispatch, 9, i, Bank);
            result.Add(id == 0xF5 ? ReadTree(reader, id, handler) : ReadTable(reader, id, handler));
        }
        return result.AsReadOnly();
    }

    private static void Require(bool condition, string field)
    {
        if (!condition) throw new InvalidDataException($"Invalid native overworld {field}.");
    }

    private static byte Immediate(BankedRomReader reader, int operand, byte opcode)
    {
        Require(reader.ReadByte(Bank, operand - 1) == opcode, "macro operand");
        return reader.ReadByte(Bank, operand);
    }

    private static NativeOverworldMacro ReadTree(BankedRomReader reader, byte id, int handler)
    {
        // The native tree handler calls a four-cell writer and advances by
        // two cells for runs. The writer chooses IDs based on prior objects.
        Require(reader.ReadByte(Bank, handler + 0x1A) == 0xCD &&
            Immediate(reader, handler + 0x23, 0x16) == 0xF1 &&
            Immediate(reader, handler + 0x27, 0x16) == 0x0F, "tree run");
        int copy = reader.ResolvePointer(Bank, reader.ReadUInt16(Bank, handler + 0x1B));
        // Independently verify the address semantics consumed by the
        // padded room mapping. Resolve the writer through the native call.
        Require(Immediate(reader, handler + 2, 0xC6) == 0x11 &&
            Immediate(reader, handler + 5, 0xE6) == 0x0F &&
            reader.ReadByte(Bank, handler + 6) == 0x20 &&
            reader.ReadByte(Bank, handler + 7) == 4 &&
            Immediate(reader, handler + 10, 0xD6) == 0x10 &&
            reader.ReadByte(Bank, handler + 14) == 0x21 &&
            reader.ReadUInt16(Bank, handler + 15) == 0xD700 &&
            reader.ReadByte(Bank, handler + 17) == 0x19 &&
            reader.ReadByte(Bank, handler + 0x28) == 0x7D &&
            reader.ReadByte(Bank, handler + 0x29) == 0x82 &&
            reader.ReadByte(Bank, handler + 0x2A) == 0x6F &&
            reader.ReadByte(Bank, copy + 9) == 0x22 &&
            reader.ReadByte(Bank, copy + 19) == 0x32 &&
            reader.ReadByte(Bank, copy + 20) == 0x7D &&
            Immediate(reader, copy + 22, 0xC6) == 0x10 &&
            reader.ReadByte(Bank, copy + 23) == 0x6F &&
            reader.ReadByte(Bank, copy + 41) == 0x22 &&
            reader.ReadByte(Bank, copy + 59) == 0x77, "tree room addresses");
        // Branch thresholds are needed for ordered object reconstruction.
        Require(Immediate(reader, copy+2, 0xFE)==0x10 &&
            Immediate(reader, copy+12, 0xFE)==0x10 &&
            Immediate(reader, copy+26, 0xFE)==0x8A &&
            Immediate(reader, copy+30, 0xFE)==0x10 &&
            Immediate(reader, copy+44, 0xFE)==0x8A &&
            Immediate(reader, copy+48, 0xFE)==0x10, "tree conditional thresholds");
        byte topLeft = Immediate(reader, copy + 4, 0x3E);
        byte topRight = Immediate(reader, copy + 14, 0x3E);
        int leftOverlap = topLeft + Immediate(reader, copy + 8, 0xC6);
        int rightOverlap = topRight + Immediate(reader, copy + 18, 0xC6);
        Require(leftOverlap <= byte.MaxValue && rightOverlap <= byte.MaxValue, "tree overlap");
        NativeMacroCell[] cells =
        [
            new(0, 0, Array.AsReadOnly(new byte[] { topLeft, (byte)leftOverlap })),
            new(1, 0, Array.AsReadOnly(new byte[] { topRight, (byte)rightOverlap })),
            new(0, 1, Array.AsReadOnly(new byte[] {
                Immediate(reader, copy + 32, 0x3E), Immediate(reader, copy + 36, 0x3E),
                Immediate(reader, copy + 40, 0x3E) })),
            new(1, 1, Array.AsReadOnly(new byte[] {
                Immediate(reader, copy + 50, 0x3E), Immediate(reader, copy + 54, 0x3E),
                Immediate(reader, copy + 58, 0x3E) }))
        ];
        return new(id, new(Bank, handler), NativeMacroContextRule.UnderlyingObjects,
            2, Array.AsReadOnly(cells));
    }

    private static NativeOverworldMacro ReadTable(BankedRomReader reader, byte id, int handler)
    {
        // Eight handlers load native relative-offset and metatile tables.
        // The pig-head handler chooses the second table from a room-status bit.
        Require(reader.ReadByte(Bank, handler) == 0xC5 &&
            reader.ReadByte(Bank, handler + 1) == 0xCD &&
            reader.ReadUInt16(Bank, handler + 2) == 0x7625 &&
            reader.ReadByte(Bank, handler + 4) == 0x01 &&
            reader.ReadByte(Bank, handler + 7) == 0x11, "macro table handler");
        int offsets = reader.ResolvePointer(Bank, reader.ReadUInt16(Bank, handler + 5));
        int ids = reader.ResolvePointer(Bank, reader.ReadUInt16(Bank, handler + 8));
        bool conditional = id == 0xFA;
        int? alternate = null;
        int jump = handler + 10;
        if (conditional)
        {
            Require(reader.ReadByte(Bank, handler + 10) == 0xF0 &&
                reader.ReadByte(Bank, handler + 11) == 0xF8 &&
                reader.ReadByte(Bank, handler + 12) == 0xE6 &&
                reader.ReadByte(Bank, handler + 13) == 0x04 &&
                reader.ReadByte(Bank, handler + 14) == 0x28 &&
                reader.ReadByte(Bank, handler + 15) == 0x03 &&
                reader.ReadByte(Bank, handler + 16) == 0x11, "macro status branch");
            alternate = reader.ResolvePointer(Bank, reader.ReadUInt16(Bank, handler + 17));
            jump = handler + 19;
        }
        Require(reader.ReadByte(Bank, jump) == 0xC3 &&
            reader.ReadUInt16(Bank, jump + 1) == 0x3582, "macro copy target");
        int count = ids - offsets - 1;
        Require(count is > 0 and <= 80 && reader.ReadByte(Bank, ids - 1) == 0xFF,
            "macro footprint bounds");
        var relative = reader.CopyBytes(Bank, offsets, count);
        var primary = reader.CopyBytes(Bank, ids, count);
        var secondary = alternate is int other ? reader.CopyBytes(Bank, other, count) : null;
        Require(!relative.Contains((byte)0xFF) && relative.Distinct().Count() == count,
            "macro relative cells");
        var cells = new List<NativeMacroCell>(count);
        for (int i = 0; i < count; i++)
        {
            // Native offsets use a 16-cell row stride. The walled pit has
            // a cell left of the anchor (encoded as previous row + 15).
            int x = relative[i] & 15;
            if (x >= 8) x -= 16;
            int y = (relative[i] - x) / 16;
            cells.Add(new(x, y, Array.AsReadOnly(secondary is null
                ? new[] { primary[i] } : new[] { primary[i], secondary[i] })));
        }
        return new(id, new(Bank, handler), conditional ? NativeMacroContextRule.RoomStatus :
            NativeMacroContextRule.Fixed, null, cells.AsReadOnly());
    }
}
