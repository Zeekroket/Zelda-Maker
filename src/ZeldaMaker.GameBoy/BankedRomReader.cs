using System.Buffers.Binary;

namespace ZeldaMaker.GameBoy;

// Bounded byte reader only; construction does not assert a game or revision.
public sealed class BankedRomReader
{
    public const int BankSize = 0x4000;
    private readonly byte[] data;
    public int BankCount => data.Length / BankSize;

    public BankedRomReader(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length == 0 || bytes.Length > 64 * BankSize || bytes.Length % BankSize != 0)
            throw new InvalidDataException("Expected whole 16 KiB banks (1–64).");
        data = bytes.ToArray();
    }

    private ReadOnlySpan<byte> Slice(int bank, int offset, int length)
    {
        if (bank < 0 || bank >= BankCount || offset < 0 || offset > BankSize ||
            length < 0 || length > BankSize - offset)
            throw new InvalidDataException("Read exceeds ROM bank bounds.");
        return data.AsSpan(bank * BankSize + offset, length);
    }

    public byte ReadByte(int bank, int offset) => Slice(bank, offset, 1)[0];

    public ushort ReadUInt16(int bank, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(Slice(bank, offset, 2));

    public byte[] CopyBytes(int bank, int offset, int length) =>
        Slice(bank, offset, length).ToArray();

    public int ResolvePointer(int dataBank, ushort address)
    {
        if (dataBank <= 0 || dataBank >= BankCount || address < 0x4000 || address >= 0x8000)
            throw new InvalidDataException("Invalid switchable-bank pointer.");
        return address - 0x4000;
    }

    public int ReadPointer(int tableBank, int tableOffset, int count, int index, int dataBank)
    {
        if (count < 1 || count > BankSize / 2 || index < 0 || index >= count)
            throw new InvalidDataException("Invalid pointer-table index or count.");
        _ = Slice(tableBank, tableOffset, count * 2);
        return ResolvePointer(dataBank, ReadUInt16(tableBank, tableOffset + index * 2));
    }
}
