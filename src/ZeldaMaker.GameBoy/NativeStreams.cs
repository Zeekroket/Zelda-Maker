namespace ZeldaMaker.GameBoy;

public enum NativeCommandKind { Object, HorizontalRun, VerticalRun, Warp }

// Raw operands are retained, not interpreted as logical assets or valid placements.
public sealed record NativeCommand(int Offset, NativeCommandKind Kind, byte Opcode,
    byte Operand1, byte Operand2, byte Operand3, byte Operand4, int Length);
public sealed record NativeEntity(int Offset, byte Position, byte TypeId);
public sealed record NativeRoomStream(int Bank, int Start, int EndExclusive, byte Animation,
    byte Floor, IReadOnlyList<NativeCommand> Commands);
public sealed record NativeEntityStream(int Bank, int Start, int EndExclusive,
    IReadOnlyList<NativeEntity> Entities);

public static class NativeStreams
{
    public static NativeRoomStream ReadRoom(BankedRomReader reader, int bank, int start)
    {
        ArgumentNullException.ThrowIfNull(reader);
        var animation = reader.ReadByte(bank, start);
        var floor = reader.ReadByte(bank, start + 1);
        var commands = new List<NativeCommand>();
        int cursor = start + 2;
        while (true)
        {
            byte opcode = reader.ReadByte(bank, cursor);
            if (opcode == 0xFE)
                return new NativeRoomStream(bank, start, cursor + 1, animation, floor, commands.AsReadOnly());
            var kind = (opcode >> 4) switch
            {
                8 => NativeCommandKind.HorizontalRun,
                12 => NativeCommandKind.VerticalRun,
                14 => NativeCommandKind.Warp,
                _ => NativeCommandKind.Object
            };
            int length = kind switch
            {
                NativeCommandKind.HorizontalRun or NativeCommandKind.VerticalRun => 3,
                NativeCommandKind.Warp => 5,
                _ => 2
            };
            // Entire command must fit in the same bank. Terminator values inside operands are data.
            byte[] raw = reader.CopyBytes(bank, cursor, length);
            commands.Add(new NativeCommand(cursor, kind, opcode, raw[1],
                length >= 3 ? raw[2] : (byte)0, length == 5 ? raw[3] : (byte)0,
                length == 5 ? raw[4] : (byte)0, length));
            cursor += length;
        }
    }

    public static NativeEntityStream ReadEntities(BankedRomReader reader, int bank, int start)
    {
        ArgumentNullException.ThrowIfNull(reader);
        var entities = new List<NativeEntity>();
        int cursor = start;
        while (true)
        {
            byte position = reader.ReadByte(bank, cursor);
            if (position == 0xFF)
                return new NativeEntityStream(bank, start, cursor + 1, entities.AsReadOnly());
            entities.Add(new NativeEntity(cursor, position, reader.ReadByte(bank, cursor + 1)));
            cursor += 2;
        }
    }
}
