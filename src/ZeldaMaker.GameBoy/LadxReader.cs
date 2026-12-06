namespace ZeldaMaker.GameBoy;

// Revision-specific structural table locations are research candidates verified
// locally before acceptance. No alternate selection or native write API.
public sealed class LadxReader
{
    private readonly BankedRomReader reader;
    public const int EntitySlotCount = 800;

    public LadxReader(VerifiedRom rom)
    {
        ArgumentNullException.ThrowIfNull(rom);
        reader = rom.Reader;
    }

    // Global structural slot numbers; this is not yet a playable room/map identity.
    public static bool IsPrimaryRoomSlot(int slot) =>
        slot >= 0 && slot < 0x316 && slot != 0x2FF;

    public NativeRoomStream ReadPrimaryRoom(int slot)
    {
        if (!IsPrimaryRoomSlot(slot))
            throw new InvalidDataException("Slot is outside the verified primary-room candidate set.");
        var table = slot switch
        {
            < 0x080 => (Bank: 0x09, Offset: 0x000, Count: 128, Index: slot, Data: 0x09),
            < 0x100 => (Bank: 0x09, Offset: 0x100, Count: 128, Index: slot - 0x080, Data: 0x1A),
            < 0x200 => (Bank: 0x0A, Offset: 0x000, Count: 256, Index: slot - 0x100, Data: 0x0A),
            < 0x300 => (Bank: 0x0B, Offset: 0x000, Count: 255, Index: slot - 0x200, Data: 0x0B),
            _ => (Bank: 0x0A, Offset: 0x3B77, Count: 22, Index: slot - 0x300, Data: 0x0A)
        };
        int start = reader.ReadPointer(table.Bank, table.Offset, table.Count, table.Index, table.Data);
        return NativeStreams.ReadRoom(reader, table.Data, start);
    }

    public NativeEntityStream ReadEntitySlot(int slot)
    {
        int start = reader.ReadPointer(0x16, 0, EntitySlotCount, slot, 0x16);
        return NativeStreams.ReadEntities(reader, 0x16, start);
    }
}
