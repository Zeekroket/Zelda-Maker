using ZeldaMaker.GameBoy;

internal static class LadxGraphicsTests
{
    private static void Put(byte[] bytes, int bank, int offset, params byte[] values) =>
        values.CopyTo(bytes, bank * BankedRomReader.BankSize + offset);

    private static bool Reject(Action action)
    {
        try { action(); return false; }
        catch (ArgumentException) { return true; }
        catch (InvalidDataException) { return true; }
    }

    public static void Run(Action<string, bool> check)
    {
        var fixture = new byte[64 * BankedRomReader.BankSize];
        Put(fixture, 0x1A, 0x2B1D, 0, 0x20, 0x80, 0x6C);
        Put(fixture, 0x1A, 0x2B21, 0, 0x20, 0x80, 0x6C);
        Put(fixture, 0x21, 0x02B1, 0, 0x50);
        Put(fixture, 0x21, 0x1000, 0, 0, 0x1F, 0, 0xE0, 3, 0, 0x7C);
        Put(fixture, 0x23, 0, 0, 0, 0, 0, 8, 0, 0, 0);
        Put(fixture, 0x2F, 0x200, 0x80, 0);
        Put(fixture, 0x2F, 0x300, 0, 0x80);
        Put(fixture, 0x2C, 0x1200, 0, 0x80);
        Put(fixture, 0x2C, 0x0800, 0x80, 0x80);
        Put(fixture, 0, 0x1BD0 + 16 * 2, 0, 0x20);
        Put(fixture, 0, 0x2000, 0x26, 0x70);
        Put(fixture, 0x2C, 0x3000, 0x80, 0);
        Put(fixture, 0x2C, 0x3040, 0, 0x80);
        // Synthetic handler: bank-selection prefix followed by page operand.
        Put(fixture, 0, 0x1BD0 + 8 * 2, 0x10, 0x20);
        Put(fixture, 0, 0x2010, 0x3E, 0x0C, 0xCD, 0, 0x21, 0xEA, 0, 0x21, 0x26, 0x71);
        Put(fixture, 0, 0x2100, 0xC5, 0x47, 0xF0, 0xFE, 0xA7);
        Put(fixture, 0x2C, 0x3100, 0x80, 0);
        Put(fixture, 0x2C, 0x3140, 0, 0x80);
        Put(fixture, 0x2C, 0x3180, 0x80, 0x80);
        Put(fixture, 0x2C, 0x31C0, 0, 0);
        var reader = new LadxGraphicsReader(new BankedRomReader(fixture));
        var context = new BackgroundContext(2, 16, 0, 0x23, 0x4000);
        var overlay = new byte[80];
        var room = new NativeOverworld(7, new(0x26, 0, 80), overlay,
            context, context with { Tileset = 3 });
        var result = reader.Render(room, 0);
        check("ladx-graphics-room-and-addresses", result.Subtiles.Count == 320 &&
            result.Subtiles[0].Source == new NativeAddress(0x2F, 0x200) &&
            result.Subtiles[1].Source == new NativeAddress(0x2C, 0x1200) &&
            result.Subtiles[20].Source == new NativeAddress(0x2C, 0x0800) &&
            result.Subtiles[21].Source == new NativeAddress(0x2C, 0x3000) &&
            result.Subtiles[319].X == 19 && result.Subtiles[319].Y == 15 &&
            result.UnresolvedCount == 0 && result.CompleteFrame()?.Width == 160 &&
            result.CompleteFrame()?.At(0,0).ColorWord == 0x1F);
        var metatile = reader.RenderMetatile(context,0,0);
        var metatileFrame = metatile.CompleteFrame();
        var roomFrame = result.CompleteFrame();
        check("ladx-graphics-metatile-context", metatileFrame is not null &&
            roomFrame is not null && metatileFrame.Width == 16 && metatileFrame.Height == 16 &&
            Enumerable.Range(0,256).All(i => metatileFrame.At(i%16,i/16) ==
                roomFrame.At(i%16,i/16)));
        var phase = reader.Render(room, 0x40);
        check("ladx-graphics-frame-page", phase.Subtiles[21].Source == new NativeAddress(0x2C, 0x3040) &&
            phase.Subtiles[21].Frame?.At(0,0).ColorWord == 0x03E0 &&
            result.Subtiles[21].Frame?.At(0,0).ColorWord == 0x001F &&
            Reject(() => reader.Render(room, 1)));
        var warpRoom = room with { Context = context with { Animation = 8 } };
        check("ladx-graphics-warp-bank-prefix",
            new[] { 0, 0x40, 0x80, 0xC0 }.Select((page, index) =>
            {
                var candidate = reader.Render(warpRoom, page);
                return candidate.UnresolvedCount == 0 &&
                    candidate.Subtiles[21].Source == new NativeAddress(0x2C, 0x3100 + page) &&
                    candidate.Subtiles[21].Frame?.At(0,0).ColorIndex == (index + 1) % 4;
            }).All(x => x));
        var malformed = (byte[])fixture.Clone();
        Put(malformed, 0, 0x2016, 1);
        var invalidPrefix = new LadxGraphicsReader(new BankedRomReader(malformed)).Render(warpRoom, 0);
        Put(malformed, 0, 0x2016, 0);
        Put(malformed, 0, 0x2100, 0);
        var invalidTarget = new LadxGraphicsReader(new BankedRomReader(malformed)).Render(warpRoom, 0);
        Put(malformed, 0, 0x1BD0 + 8 * 2, 0xFF, 0x3F);
        var truncated = new LadxGraphicsReader(new BankedRomReader(malformed)).Render(warpRoom, 0);
        check("ladx-graphics-warp-prefix-rejection",
            new[] { invalidPrefix, invalidTarget, truncated }.All(candidate =>
                candidate.UnresolvedCount == 80 &&
                candidate.Subtiles[21].Gap == GraphicsGap.AnimationNotResolved &&
                candidate.Subtiles[21].Frame is null));
        var special = reader.Render(room, 0, true);
        check("ladx-graphics-explicit-context", !result.UsesSpecialContext && special.UsesSpecialContext &&
            special.Subtiles[0].Source == new NativeAddress(0x2F, 0x300) &&
            special.Subtiles[0].Frame?.At(0,0).ColorIndex == 2 &&
            Reject(() => reader.Render(room with { SpecialRoomContextCandidate = null }, 0, true)));
        var inherited = reader.Render(room with { Context = context with { Tileset = 0x0F } }, 0);
        check("ladx-graphics-keep-previous", inherited.UnresolvedCount == 80 &&
            inherited.Subtiles[0].Gap == GraphicsGap.PreviousTilesetRequired &&
            inherited.Subtiles[0].Frame is null && inherited.CompleteFrame() is null);
        var keep = context with { Tileset = 0x0F };
        var withoutPrevious = reader.RenderMetatile(keep,0,0);
        var withPrevious = reader.RenderMetatile(keep,0,0,3);
        check("ladx-graphics-explicit-inherited-tileset",
            withoutPrevious.UnresolvedCount == 1 && withoutPrevious.InheritedTileset is null &&
            withPrevious.UnresolvedCount == 0 && withPrevious.Context == keep &&
            withPrevious.InheritedTileset == 3 &&
            withPrevious.Subtiles[0].Source == new NativeAddress(0x2F,0x300) &&
            withPrevious.CompleteFrame()?.At(0,0).ColorIndex == 2 &&
            Reject(() => reader.RenderMetatile(context,0,0,3)) &&
            Reject(() => reader.RenderMetatile(keep,0,0,0x0F)) &&
            Reject(() => reader.RenderMetatile(keep,0,0,0x3F)));
        var complex = reader.Render(room with { Context = context with { Animation = 1 } }, 0);
        check("ladx-graphics-unresolved-animation", complex.UnresolvedCount == 80 &&
            complex.Subtiles[21].Gap == GraphicsGap.AnimationNotResolved &&
            complex.Subtiles[21].Source is null);
        overlay[0] = 1;
        var bank1 = reader.Render(room, 0);
        check("ladx-graphics-unresolved-bank", bank1.UnresolvedCount == 1 &&
            bank1.Subtiles[0].Gap == GraphicsGap.VramBankNotResolved &&
            bank1.Subtiles[0].Frame is null && result.UnresolvedCount == 0);
        check("ladx-graphics-bounds", Reject(() => reader.Render(room with { Slot = 256 }, 0)) &&
            Reject(() => reader.Render(room with { Overlay = new byte[79] }, 0)) &&
            Reject(() => reader.Render(room with { Context = context with { Palette = 31 } }, 0)) &&
            Reject(() => reader.Render(room with { Context = context with { AttributeAddress = 0x7FFF } }, 0)));
    }

    public static int LocalProbe(string path)
    {
        try
        {
            var rom = VerifiedRom.Open(path);
            var renderer = new LadxOverworldRenderer(rom);
            var macros = NativeOverworldMacros.Read(rom);
            var primaryMacroCommands = renderer.Inventory.Objects.Where(x =>
                x.Id.Group == NativeRoomGroup.Overworld && x.Key.Variant == "primary" &&
                x.Id.Value is >= 0xF5 and <= 0xFD).ToArray();
            Console.WriteLine($"Native macro definitions={macros.Count}/9; primary commands={primaryMacroCommands.Length}/615");
            if (macros.Count != 9 || primaryMacroCommands.Length != 615 ||
                primaryMacroCommands.Any(x => !macros.Any(m => m.Id == x.Id.Value)))
                return 1;
            var nominal = new Dictionary<(BackgroundContext,byte),bool>();
            var gaps = new Dictionary<GraphicsGap,int>();
            var contexts = new HashSet<BackgroundContext>();
            int complete = 0, partial = 0, blocked = 0, resolved = 0, total = 0;
            foreach (var room in renderer.Inventory.Overworld)
            {
                contexts.Add(room.Context);
                try
                {
                    var candidate = renderer.RenderRoom(room.Slot, 0);
                    total += candidate.Subtiles.Count;
                    resolved += 320 - candidate.UnresolvedCount;
                    if (candidate.UnresolvedCount == 0) complete++; else partial++;
                    foreach (var tile in candidate.Subtiles.Where(x => x.Gap != GraphicsGap.None))
                        gaps[tile.Gap] = gaps.GetValueOrDefault(tile.Gap) + 1;
                    for (int i = 0; i < 80; i++)
                    {
                        var key = (room.Context,room.Overlay[i]);
                        int x = i % 10 * 2, y = i / 10 * 2;
                        bool available = new[]{0,1,20,21}.All(delta =>
                            candidate.Subtiles[y * 20 + x + delta].Gap == GraphicsGap.None);
                        nominal[key] = nominal.GetValueOrDefault(key,true) && available;
                    }
                }
                catch (InvalidDataException)
                {
                    blocked++;
                    foreach (byte id in room.Overlay) nominal[(room.Context,id)] = false;
                    Console.WriteLine($"Blocked room={room.Slot:X2}");
                }
            }
            Console.WriteLine($"Nominal rooms: complete={complete}; partial={partial}; blocked={blocked}; total={complete+partial+blocked}");
            Console.WriteLine($"Nominal resolved subtiles={resolved}/81920; readable={total}/81920");
            Console.WriteLine($"Nominal metatile/context candidates={nominal.Count(x=>x.Value)}/{nominal.Count}; contexts={contexts.Count}");
            foreach (var gap in gaps.OrderBy(x=>x.Key)) Console.WriteLine($"{gap.Key}: {gap.Value}");
            bool warpPagesComplete = true;
            foreach (int page in new[] { 0, 0x40, 0x80, 0xC0 })
            {
                var warp = renderer.RenderRoom(0xCE,page);
                Console.WriteLine($"Room-CE group={warp.Context.Animation:X2} page={page:X2}: resolved subtiles={320-warp.UnresolvedCount}/320");
                warpPagesComplete &= warp.Context.Animation == 8 && warp.UnresolvedCount == 0;
            }
            var alternates = renderer.AlternateRooms;
            int alternateCells = 0, alternateResolved = 0;
            foreach (var alternate in alternates)
            {
                var frame = renderer.RenderAlternateRoom(alternate.Room.Slot,0);
                alternateCells += alternate.Room.Overlay.Count;
                alternateResolved += 320-frame.UnresolvedCount;
                Console.WriteLine($"Alternate room {alternate.Room.Slot:X2}: resolved={320-frame.UnresolvedCount}/320");
            }
            Console.WriteLine($"Alternate overlays={alternates.Count}/6; cells={alternateCells}/480; resolved subtiles={alternateResolved}/1920");
            var macroPairs = new HashSet<(int Slot,bool Alternate,byte Id)>();
            foreach (var binding in renderer.Inventory.Objects.Where(x =>
                x.Id.Group == NativeRoomGroup.Overworld && x.Id.Value is >= 0xF5 and <= 0xFD))
                foreach (var id in macros.Single(m=>m.Id==binding.Id.Value).Cells.SelectMany(c=>c.MetatileCandidates))
                    macroPairs.Add((binding.Key.Slot,binding.Key.Variant!="primary",id));
            int macroResolved = 0, inheritedRequired = 0, inheritedResolved = 0;
            var uploads = renderer.Inventory.Overworld
                .Select(x=>(x.SpecialRoomContextCandidate ?? x.Context).Tileset)
                .Where(x=>x!=0x0F).Distinct().Order().ToArray();
            foreach (var pair in macroPairs)
            {
                var candidate = renderer.RenderMetatile(pair.Slot,pair.Id,0,pair.Alternate);
                if (candidate.UnresolvedCount==0) { macroResolved++; continue; }
                if (!candidate.Subtiles.Where(x=>x.Gap!=GraphicsGap.None)
                    .All(x=>x.Gap==GraphicsGap.PreviousTilesetRequired)) continue;
                inheritedRequired++;
                // Explicit prior-upload alternatives establish graphics
                // availability, not that every predecessor is reachable.
                if (uploads.Length!=0 && uploads.All(previous=>renderer.RenderMetatile(
                    pair.Slot,pair.Id,0,pair.Alternate,previous).UnresolvedCount==0))
                    inheritedResolved++;
            }
            Console.WriteLine($"Macro room/variant/metatile candidates={macroResolved}/{macroPairs.Count}; inherited required={inheritedRequired}; resolved with explicit previous upload alternatives={inheritedResolved}/{inheritedRequired}; upload alternatives={uploads.Length}");
            var special = renderer.RenderRoom(7,0,true);
            Console.WriteLine($"Room-07 special candidate: resolved subtiles={320-special.UnresolvedCount}/320");
            var a2 = renderer.RenderRoom(0xA2,0);
            Console.WriteLine($"A2 candidate: resolved subtiles={320-a2.UnresolvedCount}/320");
            bool preserved = VerifiedRom.Open(path).Sha256 == rom.Sha256;
            Console.WriteLine($"Source preserved: {preserved}");
            if (!preserved || blocked != 0 || contexts.Count != 81 || nominal.Count != 2598 ||
                complete != 256 || partial != 0 || total != 81920 || resolved != 81920 ||
                nominal.Count(x=>x.Value) != 2598 || !warpPagesComplete || a2.UnresolvedCount != 0 || special.UnresolvedCount != 0 ||
                alternates.Count != 6 || alternateCells != 480 || alternateResolved != 1920 ||
                macroResolved + inheritedRequired != macroPairs.Count || inheritedResolved != inheritedRequired)
                return 1;
            Console.WriteLine("PASS_LOCAL_GRAPHICS_DIAGNOSTIC (nominal/alternate overlays, CE pages and conditional macro graphics resolved; explicit prior-upload alternatives are not reachability proof)");
            return 0;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or ArgumentException)
        {
            Console.WriteLine($"FAIL local-graphics ({ex.GetType().Name})");
            return 1;
        }
    }
}
