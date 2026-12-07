using ZeldaMaker.GameBoy;

internal static class CgbGraphicsTests
{
    private static bool Reject(Action action)
    {
        try { action(); return false; }
        catch (ArgumentException) { return true; }
    }

    public static void Run(Action<string, bool> check)
    {
        byte[] tile = new byte[16];
        tile[0] = 0xA0; tile[1] = 0x60;
        check("cgb-2bpp", Enumerable.Range(0, 8).Select(x => CgbGraphics.DecodeIndex(tile, x, 0))
            .SequenceEqual(new byte[] {1,2,3,0,0,0,0,0}) &&
            CgbGraphics.DecodeIndex(tile, 0, 7) == 0);
        check("cgb-tile-addressing", CgbGraphics.TileOffset(0, false) == 0x1000 &&
            CgbGraphics.TileOffset(0x7F, false) == 0x17F0 &&
            CgbGraphics.TileOffset(0x80, false) == 0x800 &&
            CgbGraphics.TileOffset(0xFF, false) == 0xFF0 &&
            CgbGraphics.TileOffset(0xFF, true) == 0xFF0);
        check("cgb-tile-bounds", Reject(() => CgbGraphics.DecodeIndex(new byte[15], 0, 0)) &&
            Reject(() => CgbGraphics.DecodeIndex(tile, 8, 0)) &&
            Reject(() => CgbGraphics.DecodeIndex(tile, 0, -1)));

        var bank0 = new byte[0x2000]; var bank1 = new byte[0x2000];
        var palette = new byte[64]; var ids = new byte[1024]; var attrs = new byte[1024];
        // Four synthetic flat tiles at indices 0..3, palette 0 uses distinct colors.
        for (int y = 0; y < 8; y++)
        {
            bank0[16 + y * 2] = 0xFF;
            bank0[32 + y * 2 + 1] = 0xFF;
            bank0[48 + y * 2] = bank0[48 + y * 2 + 1] = 0xFF;
        }
        Array.Copy(tile, 0, bank1, 0x1000, 16);
        palette[0] = 0x34; palette[1] = 0x92;
        palette[2] = 0x1F; palette[3] = 0;
        palette[4] = 0xE0; palette[5] = 0x03;
        palette[6] = 0; palette[7] = 0x7C;
        palette[10] = 0xFF; palette[11] = 0x7F;
        check("cgb-color-words", CgbGraphics.ColorWord(palette,0,0) == 0x1234 &&
            CgbGraphics.ColorWord(palette,0,1) == 0x001F &&
            CgbGraphics.ColorWord(palette,1,1) == 0x7FFF &&
            CgbGraphics.ExpandColor(0x001F) == new CgbRgb(255,0,0) &&
            CgbGraphics.ExpandColor(0x03E0) == new CgbRgb(0,255,0) &&
            CgbGraphics.ExpandColor(0x7C00) == new CgbRgb(0,0,255) &&
            Reject(() => CgbGraphics.ColorWord(palette,8,0)));
        var flags = new CgbTileAttributes(0xEB);
        check("cgb-attributes", flags.Palette == 3 && flags.Bank == 1 &&
            flags.FlipX && flags.FlipY && flags.Priority);
        var rendered = CgbGraphics.RenderTile(bank0, bank1, palette, 0, new(0x09), false);
        check("cgb-vram-bank-palette", rendered.At(0,0).ColorWord == 0x7FFF &&
            rendered.At(0,0).ColorIndex == 1 && rendered.At(1,0).ColorIndex == 2 &&
            CgbGraphics.RenderTile(bank0,bank1,palette,0,new(1),false).At(0,0).ColorIndex == 0);
        var flipped = CgbGraphics.RenderTile(bank0,bank1,palette,0,new(0x68),false);
        check("cgb-flips", flipped.At(7,7).ColorIndex == 1 &&
            flipped.At(6,7).ColorIndex == 2 && flipped.At(5,7).ColorIndex == 3 &&
            flipped.At(0,0).ColorIndex == 0);
        var bg = CgbGraphics.RenderTile(bank0,bank1,palette,0,new(0x80),true).At(0,0);
        var transparent = CgbGraphics.RenderTile(bank0,bank1,palette,0,new(0),true,true).At(0,0);
        check("cgb-transparency", bg.ColorIndex == 0 && !bg.Transparent && bg.Priority &&
            transparent.Transparent && transparent.ColorIndex == 0 &&
            !CgbGraphics.RenderTile(bank0,bank1,palette,1,new(0),true,true).At(0,0).Transparent);
        var tall = CgbGraphics.RenderTile(bank0,bank1,palette,3,new(0x40),true,true,true);
        check("cgb-object-8x16", tall.Height == 16 && tall.At(0,0).ColorIndex == 3 &&
            tall.At(0,15).ColorIndex == 2 &&
            Reject(() => CgbGraphics.RenderTile(bank0,bank1,palette,1,new(0),false,true)));
        var solidBg = new CgbPixel(0x1F,1,true,false);
        var solidObj = new CgbPixel(0x3E0,2,false,false);
        check("cgb-priority", CgbGraphics.Composite(solidBg,solidObj,true) == solidBg &&
            CgbGraphics.Composite(solidBg,solidObj,false) == solidObj &&
            CgbGraphics.Composite(bg,solidObj with { Priority = true },true) ==
                (solidObj with { Priority = true }) &&
            CgbGraphics.Composite(solidBg,transparent,false) == solidBg &&
            CgbGraphics.Composite(solidBg with { Priority = false },solidObj with { Priority = true },true) ==
                (solidBg with { Priority = false }));
        ids[4] = 0; ids[5] = 1; ids[6] = 2; ids[7] = 3;
        attrs[5] = 1;
        var graphics = new CgbBackgroundGraphics(bank0,bank1,palette,ids,attrs,true);
        var metatile = graphics.RenderMetatile(1);
        check("cgb-metatile-composition", metatile.Width == 16 && metatile.Height == 16 &&
            metatile.At(0,0).ColorWord == 0x1234 && metatile.At(8,0).ColorWord == 0x7FFF &&
            metatile.At(0,8).ColorWord == 0x03E0 && metatile.At(8,8).ColorWord == 0x7C00);
        var overlay = new byte[80]; overlay[79] = 1;
        var room = graphics.RenderRoom(overlay);
        check("cgb-room-composition", room.Width == 160 && room.Height == 128 &&
            room.At(0,0).ColorWord == 0x1234 && room.At(159,127).ColorWord == 0x7C00 &&
            room.At(143,127).ColorWord == 0x1234 &&
            Reject(() => graphics.RenderRoom(new byte[79])));
        bank0[48] = 0; palette[6] = 1; ids[7] = 0;
        bool immutable;
        try { ((IList<CgbPixel>)room.Pixels)[0] = solidObj; immutable = false; }
        catch (NotSupportedException) { immutable = true; }
        check("cgb-graphics-ownership", immutable &&
            graphics.RenderRoom(overlay).Pixels.SequenceEqual(room.Pixels) &&
            Reject(() => new CgbBackgroundGraphics(bank0,bank1,palette,new byte[1023],attrs,true)));
        bool exact = true;
        foreach (int factor in new[]{1,2,3,4})
        {
            var scaled = room.Scale(factor);
            exact &= scaled.Width == 160 * factor && scaled.Height == 128 * factor;
            for (int y = 0; y < scaled.Height; y++)
                for (int x = 0; x < scaled.Width; x++)
                    exact &= scaled.At(x,y) == room.At(x/factor,y/factor);
            exact &= CgbGraphics.TryMapRoomCell(160*factor-1,128*factor-1,factor,out int cx,out int cy) &&
                cx == 9 && cy == 7 &&
                CgbGraphics.TryMapRoomCell(16*factor,16*factor,factor,out cx,out cy) && cx == 1 && cy == 1 &&
                !CgbGraphics.TryMapRoomCell(160*factor,0,factor,out cx,out cy) &&
                !CgbGraphics.TryMapRoomCell(-1,0,factor,out cx,out cy);
        }
        check("cgb-integer-scale-and-pointer", exact && Reject(() => room.Scale(0)) &&
            Reject(() => CgbGraphics.TryMapRoomCell(0,0,0,out _,out _)));
    }
}
