namespace ZeldaMaker.GameBoy;

// Explicit native room-state selector. The caller supplies the room-status
// byte; reading graphics does not change progression or choose a saved game.
public sealed record NativeAlternateOverworld(int StatusSlot, byte StatusMask,
    NativeOverworld Room)
{
    public bool IsSelected(byte status) => (status & StatusMask) != 0;
}

public static class NativeAlternateOverworldReader
{
    public static IReadOnlyList<NativeAlternateOverworld> Read(VerifiedRom rom, NativeInventory inventory)
    {
        ArgumentNullException.ThrowIfNull(rom);
        ArgumentNullException.ThrowIfNull(inventory);
        if (inventory.SourceSha256 != rom.Sha256)
            throw new ArgumentException("Inventory belongs to another ROM.");
        return Read(rom.Reader, inventory.Overworld, inventory.Rooms);
    }

    // Lower-level entry point for synthetic fixtures, not identity verification.
    public static IReadOnlyList<NativeAlternateOverworld> Read(BankedRomReader reader,
        IReadOnlyList<NativeOverworld> primary, IReadOnlyList<NativeRoomRecord> rooms)
    {
        ArgumentNullException.ThrowIfNull(reader);
        // Verified US v1.2 native room-stream and GBC-overlay selector operands.
        (int Slot, int StatusSlot, int StreamOperand, int OverlayBranch)[] bindings =
        [
            (0x06,0x06,0x31F4,0x2DEE), (0x0E,0x0E,0x31C4,0x2DBE),
            (0x1B,0x2B,0x3204,0x2DFE), (0x2B,0x2B,0x3214,0x2E0E),
            (0x79,0x79,0x31E4,0x2DDE), (0x8C,0x8C,0x31D4,0x2DCE)
        ];
        Require(reader.ReadByte(0x20,0x2E1C) == 0x3E &&
            reader.ReadByte(0x20,0x2E1D) == 0x27 &&
            reader.ReadUInt16(0x20,0x2E1E) == 0xD7E0, "overlay bank");
        var result = new List<NativeAlternateOverworld>(6);
        foreach (var (slot,statusSlot,streamOperand,branch) in bindings)
        {
            // Both native selectors test the same persisted status bit.
            Guard(reader, 0, streamOperand - 12, slot, statusSlot, 0x0C);
            Require(reader.ReadByte(0,streamOperand-1) == 0x01, "stream operand");
            Guard(reader, 0x20, branch, slot, statusSlot, slot == 0x2B ? 0x10 : 0x0C);
            Require(reader.ReadByte(0x20,branch+11) == 0x21, "overlay operand");
            var original = primary.Single(x => x.Slot == slot);
            var alternate = rooms.Single(x => x.Slot == slot &&
                x.Group == NativeRoomGroup.Overworld && x.Evidence == RoomEvidence.AlternateCandidate);
            Require(alternate.Pointer.Location == new NativeAddress(0,streamOperand) &&
                alternate.Pointer.Address == reader.ReadUInt16(0,streamOperand) &&
                alternate.Stream is not null, "stream association");
            int offset = reader.ResolvePointer(0x27,reader.ReadUInt16(0x20,branch+12));
            var overlay = reader.CopyBytes(0x27,offset,80);
            result.Add(new(statusSlot,0x10,original with
            {
                OverlayStorage = new(0x27,offset,offset+80),
                Overlay = Array.AsReadOnly(overlay),
                Context = original.Context with { Animation = alternate.Stream!.Animation },
                SpecialRoomContextCandidate = null
            }));
        }
        Require(result.Select(x=>x.Room.OverlayStorage).Distinct().Count() == 6 &&
            result.All(x=>x.Room.OverlayStorage.Start >= 52*80), "overlay storage");
        for (int i=0;i<result.Count;i++)
            for (int j=i+1;j<result.Count;j++)
                Require(!result[i].Room.OverlayStorage.Overlaps(result[j].Room.OverlayStorage), "overlay overlap");
        return result.AsReadOnly();
    }

    private static void Guard(BankedRomReader reader,int bank,int offset,int slot,int statusSlot,int skip)
    {
        Require(reader.ReadByte(bank,offset) == 0xFE &&
            reader.ReadByte(bank,offset+1) == slot &&
            reader.ReadByte(bank,offset+2) == 0x20 &&
            reader.ReadByte(bank,offset+3) == skip &&
            reader.ReadByte(bank,offset+4) == 0xFA &&
            reader.ReadUInt16(bank,offset+5) == 0xD800 + statusSlot &&
            reader.ReadUInt16(bank,offset+7) == 0x10E6 &&
            reader.ReadByte(bank,offset+9) == 0x28, "status selector");
    }

    private static void Require(bool condition,string field)
    {
        if (!condition) throw new InvalidDataException($"Invalid native alternate overworld {field}.");
    }
}
