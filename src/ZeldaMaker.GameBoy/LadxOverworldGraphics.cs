namespace ZeldaMaker.GameBoy;

// Resolution describes available ROM-derived candidate pixels, never runtime
// authenticity. Missing graphics are not silently replaced with zero tiles.
public enum GraphicsGap { None, VramBankNotResolved, PreviousTilesetRequired, AnimationNotResolved, TileUploadNotResolved }

public sealed record LadxSubtileCandidate(int X, int Y, byte TileId,
    CgbTileAttributes Attributes, NativeAddress? Source, GraphicsGap Gap, CgbFrame? Frame);

public sealed record LadxRoomGraphicsCandidate(int Slot, BackgroundContext Context,
    bool UsesSpecialContext, int FramePageOffset, IReadOnlyList<byte> PaletteBytes,
    IReadOnlyList<LadxSubtileCandidate> Subtiles)
{
    public int UnresolvedCount => Subtiles.Count(x => x.Gap != GraphicsGap.None);
    public CgbFrame? CompleteFrame()
    {
        if (UnresolvedCount != 0) return null;
        var pixels = new CgbPixel[160 * 128];
        foreach (var tile in Subtiles)
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    pixels[(tile.Y * 8 + y) * 160 + tile.X * 8 + x] = tile.Frame!.At(x, y);
        return new(160, 128, pixels);
    }
}

public sealed record LadxMetatileGraphicsCandidate(byte Metatile, BackgroundContext Context,
    int FramePageOffset, IReadOnlyList<LadxSubtileCandidate> Subtiles, byte? InheritedTileset = null)
{
    public int UnresolvedCount => Subtiles.Count(x => x.Gap != GraphicsGap.None);
    public CgbFrame? CompleteFrame()
    {
        if (UnresolvedCount != 0) return null;
        var pixels = new CgbPixel[256];
        foreach (var tile in Subtiles)
            for (int y=0;y<8;y++)
                for (int x=0;x<8;x++)
                    pixels[(tile.Y*8+y)*16+tile.X*8+x] = tile.Frame!.At(x,y);
        return new(16,16,pixels);
    }
}

// Revision-bound production entry point. The native inventory and graphics
// reader share a single immutable verified ROM snapshot.
public sealed class LadxOverworldRenderer
{
    private readonly LadxGraphicsReader graphics;
    public NativeInventory Inventory { get; }
    public IReadOnlyList<NativeAlternateOverworld> AlternateRooms { get; }
    public IReadOnlyList<NativeOverworldMacro> Macros { get; }

    public LadxOverworldRenderer(VerifiedRom rom)
    {
        ArgumentNullException.ThrowIfNull(rom);
        Inventory = NativeInventory.Read(rom);
        graphics = new LadxGraphicsReader(rom.Reader);
        AlternateRooms = NativeAlternateOverworldReader.Read(rom, Inventory);
        Macros = NativeOverworldMacros.Read(rom);
    }

    // Native overworld selection is the verified room-07 loader exception;
    // RenderRoom retains explicit nominal/structural comparison access.
    public LadxRoomGraphicsCandidate RenderNativeRoom(int slot, int framePageOffset) =>
        RenderRoom(slot, framePageOffset, useSpecialContext: slot == 0x07);

    public LadxRoomGraphicsCandidate RenderAlternateRoom(int slot, int framePageOffset)
    {
        var alternate = AlternateRooms.SingleOrDefault(x => x.Room.Slot == slot)
            ?? throw new ArgumentException("No native alternate overworld room.", nameof(slot));
        return graphics.Render(alternate.Room, framePageOffset);
    }

    public LadxMetatileGraphicsCandidate RenderMetatile(int slot, byte metatile,
        int framePageOffset, bool alternate = false, byte? inheritedTileset = null)
    {
        if ((uint)slot >= 256) throw new ArgumentOutOfRangeException(nameof(slot));
        var room = alternate
            ? (AlternateRooms.SingleOrDefault(x => x.Room.Slot == slot)
                ?? throw new ArgumentException("No native alternate overworld room.")).Room
            : Inventory.Overworld[slot];
        var context = room.SpecialRoomContextCandidate ?? room.Context;
        if (inheritedTileset is byte previous && !Inventory.Overworld.Any(x =>
            (x.SpecialRoomContextCandidate ?? x.Context).Tileset == previous && previous != 0x0F))
            throw new ArgumentException("Inherited tileset is not an observed native overworld upload.");
        return graphics.RenderMetatile(context, metatile, framePageOffset, inheritedTileset);
    }

    public LadxRoomGraphicsCandidate RenderRoom(int slot, int framePageOffset,
        bool useSpecialContext = false)
    {
        if ((uint)slot >= 256) throw new ArgumentOutOfRangeException(nameof(slot));
        return graphics.Render(Inventory.Overworld[slot], framePageOffset, useSpecialContext);
    }
}

// Bounded lower-level reader for exact US v1.2 metadata or synthetic fixtures.
// Locations were confirmed by native-loader diagnostics and A2 comparison.
// No game code/data is copied into this source. Dynamic uploads, keep-previous
// tilesets and non-direct animation handlers deliberately remain unresolved.
public sealed class LadxGraphicsReader
{
    private readonly BankedRomReader reader;
    private readonly byte[] metatiles;
    private readonly byte[] common = new byte[CgbGraphics.VramBankSize];
    private readonly NativeAddress?[] commonSources = new NativeAddress?[512];
    private const int AnimationTable = 0x1BD0;
    private static bool IsDirectPage(int group) =>
        group is 2 or 3 or 5 or 8 or 9 or 10 or 11 or 12 or 13 or 14 or 15 or 16;

    public LadxGraphicsReader(BankedRomReader reader)
    {
        this.reader = reader ?? throw new ArgumentNullException(nameof(reader));
        metatiles = reader.CopyBytes(0x1A, 0x2B1D, 1024);
        Upload(0x2C, 0x1200, 0x600, common, commonSources, 0x1200);
        Upload(0x2C, 0x0C00, 0x400, common, commonSources, 0x0C00);
        Upload(0x2C, 0x0800, 0x800, common, commonSources, 0x0800);
    }

    private void Upload(int bank, int offset, int length, byte[] destination,
        NativeAddress?[] sources, int target)
    {
        if (target < 0 || target % 16 != 0 || length <= 0 || length % 16 != 0 ||
            target > destination.Length - length)
            throw new InvalidDataException("Invalid graphics upload range.");
        reader.CopyBytes(bank, offset, length).CopyTo(destination, target);
        for (int i = 0; i < length; i += 16)
            sources[(target + i) / 16] = new(bank, offset + i);
    }

    private bool HasWarpBankPrefix(int handler)
    {
        if (handler > BankedRomReader.BankSize - 10) return false;
        // LD A, base graphics bank; CALL home bank adjustment;
        // LD [ROM bank select], A; LD H, graphics page.
        if (reader.ReadByte(0, handler) != 0x3E ||
            reader.ReadByte(0, handler + 1) != 0x0C ||
            reader.ReadByte(0, handler + 2) != 0xCD ||
            reader.ReadByte(0, handler + 5) != 0xEA ||
            reader.ReadUInt16(0, handler + 6) != 0x2100 ||
            reader.ReadByte(0, handler + 8) != 0x26) return false;
        int target = reader.ReadUInt16(0, handler + 3);
        // Verify the adjustment routine begins by saving BC, retaining the
        // bank argument and reading the hardware-mode flag.
        return target <= BankedRomReader.BankSize - 5 &&
            reader.ReadByte(0, target) == 0xC5 &&
            reader.ReadByte(0, target + 1) == 0x47 &&
            reader.ReadByte(0, target + 2) == 0xF0 &&
            reader.ReadByte(0, target + 3) == 0xFE &&
            reader.ReadByte(0, target + 4) == 0xA7;
    }

    public LadxRoomGraphicsCandidate Render(NativeOverworld room, int framePageOffset,
        bool useSpecialContext = false)
    {
        ArgumentNullException.ThrowIfNull(room);
        if ((uint)room.Slot >= 256 || room.Overlay.Count != 80)
            throw new ArgumentException("Expected a primary overworld overlay.");
        if (framePageOffset is not (0 or 0x40 or 0x80 or 0xC0))
            throw new ArgumentOutOfRangeException(nameof(framePageOffset));
        var context = useSpecialContext
            ? room.SpecialRoomContextCandidate ?? throw new ArgumentException("No special context candidate.")
            : room.Context;
        var prepared = Prepare(context, framePageOffset);
        var subtiles = new LadxSubtileCandidate[320];
        for (int cell=0;cell<80;cell++)
            for (int part=0;part<4;part++)
            {
                int x=cell%10*2+part%2, y=cell/10*2+part/2;
                subtiles[y*20+x] = RenderPart(prepared,context,room.Overlay[cell],part,x,y);
            }
        return new(room.Slot,context,useSpecialContext,framePageOffset,
            Array.AsReadOnly(prepared.Palette),Array.AsReadOnly(subtiles));
    }

    public LadxMetatileGraphicsCandidate RenderMetatile(BackgroundContext context,
        byte metatile,int framePageOffset,byte? inheritedTileset = null)
    {
        var prepared = Prepare(context,framePageOffset,inheritedTileset);
        var subtiles = new LadxSubtileCandidate[4];
        for (int part=0;part<4;part++)
            subtiles[part] = RenderPart(prepared,context,metatile,part,part%2,part/2);
        return new(metatile,context,framePageOffset,Array.AsReadOnly(subtiles),inheritedTileset);
    }

    private sealed record Prepared(byte[] Bank0,byte[] Bank1,NativeAddress?[] Sources,
        byte[] Palette,byte[] Attributes);

    private Prepared Prepare(BackgroundContext context,int framePageOffset,byte? inheritedTileset = null)
    {
        if (framePageOffset is not (0 or 0x40 or 0x80 or 0xC0))
            throw new ArgumentOutOfRangeException(nameof(framePageOffset));
        var bank0 = (byte[])common.Clone();
        var sources = (NativeAddress?[])commonSources.Clone();
        var bank1 = new byte[CgbGraphics.VramBankSize];
        if (inheritedTileset is byte previous &&
            (context.Tileset != 0x0F || previous == 0x0F || previous > 0x3E))
            throw new ArgumentException("Expected an explicit previous tileset for a keep-previous context.");
        byte effectiveTileset = inheritedTileset ?? context.Tileset;
        if (effectiveTileset != 0x0F)
        {
            int offset = effectiveTileset * 0x100;
            Upload(0x2F, offset, 0x200, bank0, sources, 0x1000);
        }
        // This is an explicit graphics page offset, not a game-frame clock.
        // Group 0 has no animation upload; all nonzero groups invalidate the
        // four common animation tiles until their source is resolved.
        if (context.Animation != 0)
        {
            Array.Fill(sources, null, 0x16C, 4);
            if (IsDirectPage(context.Animation))
            {
                int handler = reader.ReadUInt16(0, AnimationTable + context.Animation * 2);
                int pageInstruction = handler;
                // The revised warp animation handler explicitly restores the
                // graphics bank before selecting its page. Only recognize
                // this prefix for group 08, not arbitrary handler scanning.
                if (context.Animation == 8 && HasWarpBankPrefix(handler))
                    pageInstruction += 8;
                if (pageInstruction < 0x3FFF && reader.ReadByte(0, pageInstruction) == 0x26)
                {
                    int high = reader.ReadByte(0, pageInstruction + 1);
                    if (high >= 0x40 && high < 0x80)
                        Upload(0x2C, ((high - 0x40) << 8) + framePageOffset,
                            0x40, bank0, sources, 0x16C0);
                }
            }
            if (context.Animation == 7) Array.Fill(sources, null, 0x10C, 4);
        }
        int paletteOffset = reader.ReadPointer(0x21, 0x02B1, 31, context.Palette, 0x21);
        var palette = reader.CopyBytes(0x21, paletteOffset, 64);
        var attributes = reader.CopyBytes(context.AttributeBank,
            reader.ResolvePointer(context.AttributeBank, context.AttributeAddress), 1024);
        return new(bank0,bank1,sources,palette,attributes);
    }

    private LadxSubtileCandidate RenderPart(Prepared prepared,BackgroundContext context,
        byte metatile,int part,int x,int y)
    {
        int entry = metatile * 4 + part;
        byte tile = metatiles[entry];
        var attr = new CgbTileAttributes(prepared.Attributes[entry]);
        int offset = CgbGraphics.TileOffset(tile, false);
        NativeAddress? source = attr.Bank == 0 ? prepared.Sources[offset / 16] : null;
        GraphicsGap gap = source is not null ? GraphicsGap.None :
            attr.Bank != 0 ? GraphicsGap.VramBankNotResolved :
            context.Animation != 0 && (tile is >= 0x6C and <= 0x6F ||
                context.Animation == 7 && tile is >= 0x0C and <= 0x0F)
                ? GraphicsGap.AnimationNotResolved :
            context.Tileset == 0x0F && tile < 0x20
                ? GraphicsGap.PreviousTilesetRequired : GraphicsGap.TileUploadNotResolved;
        CgbFrame? frame = source is null ? null :
            CgbGraphics.RenderTile(prepared.Bank0, prepared.Bank1, prepared.Palette, tile, attr, false);
        return new(x,y,tile,attr,source,gap,frame);
    }
}
