using System.Buffers.Binary;

namespace ZeldaMaker.GameBoy;

// Canonical hardware values, not emulator display-corrected RGB.
public readonly record struct CgbPixel(ushort ColorWord, byte ColorIndex, bool Priority, bool Transparent);
public readonly record struct CgbRgb(byte R, byte G, byte B);

public readonly record struct CgbTileAttributes(byte Raw)
{
    public int Palette => Raw & 7;
    public int Bank => (Raw >> 3) & 1;
    public bool FlipX => (Raw & 0x20) != 0;
    public bool FlipY => (Raw & 0x40) != 0;
    public bool Priority => (Raw & 0x80) != 0;
}

public sealed class CgbFrame
{
    private readonly CgbPixel[] pixels;
    public int Width { get; }
    public int Height { get; }
    public IReadOnlyList<CgbPixel> Pixels { get; }

    internal CgbFrame(int width, int height, CgbPixel[] owned)
    {
        if (width <= 0 || height <= 0 || owned.Length != checked(width * height))
            throw new ArgumentException("Invalid frame dimensions.");
        Width = width;
        Height = height;
        pixels = owned;
        Pixels = Array.AsReadOnly(pixels);
    }

    public CgbPixel At(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
            throw new ArgumentOutOfRangeException(nameof(x));
        return pixels[y * Width + x];
    }

    public CgbFrame Scale(int factor)
    {
        if (factor < 1) throw new ArgumentOutOfRangeException(nameof(factor));
        int width = checked(Width * factor), height = checked(Height * factor);
        var result = new CgbPixel[checked(width * height)];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                result[y * width + x] = pixels[(y / factor) * Width + x / factor];
        return new(width, height, result);
    }
}

public static class CgbGraphics
{
    public const int VramBankSize = 0x2000;
    public const int PaletteBytes = 64;
    public const int TileBytes = 16;

    // Hardware addresses relative to VRAM 0x8000, not a ROM address.
    public static int TileOffset(byte index, bool unsignedAddressing) =>
        unsignedAddressing ? index * TileBytes : 0x1000 + (sbyte)index * TileBytes;

    public static byte DecodeIndex(ReadOnlySpan<byte> tile, int x, int y)
    {
        if (tile.Length != TileBytes) throw new ArgumentException("Expected 16-byte tile.");
        if ((uint)x >= 8 || (uint)y >= 8) throw new ArgumentOutOfRangeException(nameof(x));
        int bit = 7 - x;
        return (byte)(((tile[y * 2] >> bit) & 1) | (((tile[y * 2 + 1] >> bit) & 1) << 1));
    }

    public static ushort ColorWord(ReadOnlySpan<byte> palettes, int palette, int index)
    {
        if (palettes.Length != PaletteBytes || (uint)palette >= 8 || (uint)index >= 4)
            throw new ArgumentException("Invalid CGB palette storage or index.");
        return (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(
            palettes.Slice((palette * 4 + index) * 2, 2)) & 0x7FFF);
    }

    public static CgbRgb ExpandColor(ushort canonical)
    {
        static byte Expand(int five) => (byte)((five << 3) | (five >> 2));
        return new(Expand(canonical & 31), Expand((canonical >> 5) & 31),
            Expand((canonical >> 10) & 31));
    }

    public static CgbFrame RenderTile(ReadOnlySpan<byte> bank0, ReadOnlySpan<byte> bank1,
        ReadOnlySpan<byte> palettes, byte tileIndex, CgbTileAttributes attributes,
        bool unsignedAddressing, bool isObject = false, bool tallObject = false)
    {
        if (bank0.Length != VramBankSize || bank1.Length != VramBankSize ||
            palettes.Length != PaletteBytes || (tallObject && !isObject))
            throw new ArgumentException("Invalid CGB graphics input.");
        if (isObject && !unsignedAddressing)
            throw new ArgumentException("Objects use unsigned tile addressing.");
        var bank = attributes.Bank == 0 ? bank0 : bank1;
        int height = tallObject ? 16 : 8;
        var pixels = new CgbPixel[8 * height];
        int start = TileOffset(tallObject ? (byte)(tileIndex & 0xFE) : tileIndex, unsignedAddressing);
        for (int y = 0; y < height; y++)
        {
            int sourceY = attributes.FlipY ? height - 1 - y : y;
            var tile = bank.Slice(start + sourceY / 8 * TileBytes, TileBytes);
            for (int x = 0; x < 8; x++)
            {
                byte index = DecodeIndex(tile, attributes.FlipX ? 7 - x : x, sourceY % 8);
                pixels[y * 8 + x] = new(ColorWord(palettes, attributes.Palette, index),
                    index, attributes.Priority, isObject && index == 0);
            }
        }
        return new(8, height, pixels);
    }

    // One already-selected object pixel versus a background pixel. OAM object
    // selection/order and LCD/window state are independent caller concerns.
    public static CgbPixel Composite(CgbPixel background, CgbPixel obj, bool bgMasterPriority)
    {
        if (obj.Transparent) return background;
        if (bgMasterPriority && background.ColorIndex != 0 &&
            (background.Priority || obj.Priority)) return background;
        return obj;
    }

    // Coordinates are already physical pixels relative to the rendered room.
    // DIP-to-device conversion and real monitor changes belong to the WPF caller.
    public static bool TryMapRoomCell(int physicalX, int physicalY, int scale, out int x, out int y)
    {
        if (scale < 1) throw new ArgumentOutOfRangeException(nameof(scale));
        x = y = -1;
        if (physicalX < 0 || physicalY < 0 ||
            physicalX >= 160L * scale || physicalY >= 128L * scale) return false;
        x = physicalX / scale / 16;
        y = physicalY / scale / 16;
        return true;
    }
}

// Explicit resolved graphics inputs. This is not yet a ROM loader or a proof
// of authentic LADX context/animation; no implicit defaults or fallback art.
public sealed class CgbBackgroundGraphics
{
    private readonly byte[] bank0, bank1, palettes, tileIds, attributes;
    private readonly bool unsignedAddressing;

    public CgbBackgroundGraphics(ReadOnlySpan<byte> bank0, ReadOnlySpan<byte> bank1,
        ReadOnlySpan<byte> palettes, ReadOnlySpan<byte> tileIds, ReadOnlySpan<byte> attributes,
        bool unsignedAddressing)
    {
        if (bank0.Length != CgbGraphics.VramBankSize || bank1.Length != CgbGraphics.VramBankSize ||
            palettes.Length != CgbGraphics.PaletteBytes || tileIds.Length != 256 * 4 ||
            attributes.Length != 256 * 4)
            throw new ArgumentException("Expected complete CGB graphics and metatile tables.");
        this.bank0 = bank0.ToArray();
        this.bank1 = bank1.ToArray();
        this.palettes = palettes.ToArray();
        this.tileIds = tileIds.ToArray();
        this.attributes = attributes.ToArray();
        this.unsignedAddressing = unsignedAddressing;
    }

    private static void Copy(CgbFrame source, CgbPixel[] target, int stride, int left, int top)
    {
        for (int y = 0; y < source.Height; y++)
            for (int x = 0; x < source.Width; x++)
                target[(top + y) * stride + left + x] = source.At(x, y);
    }

    public CgbFrame RenderMetatile(byte id)
    {
        var pixels = new CgbPixel[16 * 16];
        for (int part = 0; part < 4; part++)
        {
            int index = id * 4 + part;
            var tile = CgbGraphics.RenderTile(bank0, bank1, palettes, tileIds[index],
                new(attributes[index]), unsignedAddressing);
            Copy(tile, pixels, 16, part % 2 * 8, part / 2 * 8);
        }
        return new(16, 16, pixels);
    }

    public CgbFrame RenderRoom(ReadOnlySpan<byte> overlay)
    {
        if (overlay.Length != 80) throw new ArgumentException("Expected 10x8 metatiles.");
        var pixels = new CgbPixel[160 * 128];
        for (int i = 0; i < overlay.Length; i++)
            Copy(RenderMetatile(overlay[i]), pixels, 160, i % 10 * 16, i / 10 * 16);
        return new(160, 128, pixels);
    }
}
