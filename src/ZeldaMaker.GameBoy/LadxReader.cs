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
        return new NativeDomainReader(reader).ReadSlotRoom(slot).Stream
            ?? throw new InvalidDataException("Primary room stream is missing.");
    }

    public NativeEntityStream ReadEntitySlot(int slot)
    {
        int start = reader.ReadPointer(0x16, 0, EntitySlotCount, slot, 0x16);
        return NativeStreams.ReadEntities(reader, 0x16, start);
    }
}
