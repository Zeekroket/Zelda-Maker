using ZeldaMaker.Core;
using ZeldaMaker.GameBoy;
using System.Text.Json;

internal static class NativeModelTests
{
    private static bool Reject(Action action)
    {
        try { action(); return false; }
        catch (InvalidDataException) { return true; }
    }

    private static void Put(byte[] data, int bank, int offset, params byte[] bytes) =>
        bytes.CopyTo(data, bank * BankedRomReader.BankSize + offset);

    private static void Word(byte[] data, int bank, int offset, int value) =>
        Put(data, bank, offset, (byte)value, (byte)(value >> 8));

    public static void Run(Action<string, bool> check)
    {
        check("model-room-group-boundaries",
            NativeModelRules.GroupOf(0) == NativeRoomGroup.Overworld &&
            NativeModelRules.GroupOf(0xFF) == NativeRoomGroup.Overworld &&
            NativeModelRules.GroupOf(0x100) == NativeRoomGroup.IndoorA &&
            NativeModelRules.GroupOf(0x2FF) == NativeRoomGroup.IndoorB &&
            NativeModelRules.GroupOf(0x31F) == NativeRoomGroup.ColorOrSpecial &&
            Reject(() => NativeModelRules.GroupOf(-1)) && Reject(() => NativeModelRules.GroupOf(800)));
        var primary = NativeModelRules.RoomIdentity(0xA2, RoomEvidence.Primary);
        check("model-room-variant-identity", primary == LinkAwakeningDxProfile.DefaultEditorRoom &&
            primary != NativeModelRules.RoomIdentity(0xA2, RoomEvidence.AlternateCandidate) &&
            primary != NativeModelRules.RoomIdentity(0x1A2, RoomEvidence.Primary) &&
            primary != NativeModelRules.RoomIdentity(0xA2, RoomEvidence.Unresolved));
        check("model-map-contexts", NativeModelRules.MapContext(0).Group == NativeRoomGroup.IndoorA &&
            NativeModelRules.MapContext(6).Group == NativeRoomGroup.IndoorB &&
            NativeModelRules.MapContext(11).MapId == 0xFF &&
            NativeModelRules.MapContext(11).Group == NativeRoomGroup.ColorOrSpecial &&
            NativeModelRules.MapContext(12).Variant == "collapsed-candidate" &&
            Reject(() => NativeModelRules.MapContext(13)));
        check("model-map-zero-and-boundaries",
            NativeModelRules.LayoutTarget(NativeModelRules.MapContext(0), 0) is null &&
            NativeModelRules.LayoutTarget(NativeModelRules.MapContext(0), 0x12) == 0x112 &&
            NativeModelRules.LayoutTarget(NativeModelRules.MapContext(6), 0xFF) is null &&
            NativeModelRules.LayoutTarget(NativeModelRules.MapContext(11), 0x15) == 0x315 &&
            NativeModelRules.LayoutTarget(NativeModelRules.MapContext(11), 0x16) is null);
        check("model-warp-structural-targets", NativeModelRules.WarpTarget(0, 0xFF, 0xA2) == 0xA2 &&
            NativeModelRules.WarpTarget(1, 5, 0x12) == 0x112 &&
            NativeModelRules.WarpTarget(2, 6, 0x12) == 0x212 &&
            NativeModelRules.WarpTarget(1, 0x1A, 0x12) == 0x112 &&
            NativeModelRules.WarpTarget(1, 0xFF, 0x15) == 0x315 &&
            NativeModelRules.WarpTarget(1, 0xFF, 0x16) is null &&
            NativeModelRules.WarpTarget(1, 6, 0xFF) is null &&
            NativeModelRules.WarpTarget(3, 0, 0) is null);
        var obj = new NativeCommand(2, NativeCommandKind.Object, 0x12, 0x44, 0, 0, 0, 2);
        var run = new NativeCommand(2, NativeCommandKind.HorizontalRun, 0x82, 0x12, 0x44, 0, 0, 3);
        var warp = new NativeCommand(2, NativeCommandKind.Warp, 0xE1, 0, 0, 0, 0, 5);
        check("model-object-namespaces", NativeModelRules.ObjectId(NativeRoomGroup.Overworld, obj) ==
            NativeModelRules.ObjectId(NativeRoomGroup.Overworld, run) &&
            NativeModelRules.ObjectId(NativeRoomGroup.Overworld, obj) !=
            NativeModelRules.ObjectId(NativeRoomGroup.IndoorA, obj) &&
            Reject(() => NativeModelRules.ObjectId(NativeRoomGroup.Overworld, warp)));
        var a = new NativeSpan(1, 10, 20);
        var b = new NativeSpan(1, 15, 25);
        var adjacent = new NativeSpan(1, 25, 30);
        var separate = new NativeSpan(2, 10, 20);
        var key = new NativeRecordKey(NativeDomain.Room, 1, "primary");
        var audit = NativeModelRules.Audit(new NativeStorageUse[]
        {
            new(key, a), new(new(NativeDomain.Room, 2, "primary"), a),
            new(new(NativeDomain.Room, 1, "alternate-candidate"), b),
            new(new(NativeDomain.Room, 3, "primary"), adjacent),
            new(new(NativeDomain.Room, 4, "primary"), separate)
        });
        check("model-storage-aliases", audit.DistinctSpans.Count == 4 &&
            audit.Aliases.Count == 1 && audit.Aliases[0].Records.Count == 2 &&
            audit.Aliases[0].Span == a && audit.Aliases[0].Records[0] == key);
        check("model-storage-overlaps", audit.Overlaps.Count == 1 &&
            audit.Overlaps[0].First == a && audit.Overlaps[0].Second == b &&
            !b.Overlaps(adjacent) && !a.Overlaps(separate) &&
            Reject(() => _ = new NativeSpan(64, 0, 1)) &&
            Reject(() => _ = new NativeSpan(1, 1, 1)) &&
            Reject(() => _ = new NativeSpan(1, 0, 0x4001)));

        byte[] fixture = new byte[VerifiedRom.Size];
        // Synthetic table entries and streams; no original game bytes.
        Word(fixture, 0x09, 0x144, 0x4200);
        Put(fixture, 0x1A, 0x200, 1, 2, 0xFE);
        Word(fixture, 0x0B, 0x1FE, 0x7FFF);
        Word(fixture, 0x0A, 0x3B77 + 0x16 * 2, 0x4300);
        Word(fixture, 0x0A, 0, 0x4300);
        Put(fixture, 0x0A, 0x300, 0, 0, 0xFE);
        int[] operands = [0x31F4, 0x31C4, 0x3204, 0x3214, 0x31E4, 0x31D4, 0x3198];
        foreach (int operand in operands)
        {
            Put(fixture, 0, operand - 1, 0x01);
            Word(fixture, 0, operand, 0x4300);
        }
        Put(fixture, 0x09, 0x300, 1, 2, 0xFE);
        Put(fixture, 0x1A, 0x300, 1, 2, 0xFE);
        Put(fixture, 0x14, 0x560 + 799, 0x42);
        Put(fixture, 0x14, 543, 0xA3);
        Put(fixture, 0x14, 0x220 + 11 * 64, 0, 0x15, 0x16);
        Word(fixture, 0x20, 0, 0x4123);
        Put(fixture, 0x20, 2, 0x06);
        Word(fixture, 0x20, 0x322, 0x4567);
        Word(fixture, 0x20, 0x324, 0x1234);
        Word(fixture, 0x1C, 1, 0x4100);
        Put(fixture, 0x1C, 0x741, 0x82);
        Put(fixture, 0x02, 0x100, 1, 2, 0xFE);
        Word(fixture, 0x1C, 3, 0x7FFF);
        Put(fixture, 0x1C, 0x742, 0x02);
        Put(fixture, 0x20, 0x30DB, 1);
        Put(fixture, 0x20, 0x33FF, 1, 2, 3, 4);
        Put(fixture, 0x20, 0x30DB + 799, 2);
        Put(fixture, 0x20, 0x364B, 5, 6, 7, 8);
        Put(fixture, 0x20, 0x30DB + 255, 1);
        Put(fixture, 0x20, 0x30DB + 256, 2);
        Put(fixture, 0x26, 0xCB * 80, 0x55);
        Put(fixture, 0x27, 0, 0x66);
        Put(fixture, 0x3F, 0x3FCC, 0x99); // Obsolete extension must not be used.
        Put(fixture, 0x20, 0x2E7B + 0x36, 0x11);
        Put(fixture, 0x20, 0x2E7B + 3, 0x12, 0x13);
        Put(fixture, 0x21, 0x2EF + 0xCC, 0x22);
        Put(fixture, 0x1A, 0x2476 + 0xCC, 0x23);
        Word(fixture, 0x1A, 0x1E76 + 0xCC * 2, 0x4567);
        var reader = new NativeDomainReader(new BankedRomReader(fixture));
        var parsed = reader.ReadSlotRoom(0xA2);
        check("model-primary-pointer-and-storage", parsed.HasPrimaryStructure && parsed.Id == primary &&
            parsed.Pointer.Location == new NativeAddress(0x09, 0x144) &&
            parsed.Storage == new NativeSpan(0x1A, 0x200, 0x203));
        var invalid = reader.ReadSlotRoom(0x2FF);
        var shared = reader.ReadSlotRoom(0x316);
        check("model-unresolved-candidates", invalid.Evidence == RoomEvidence.Unresolved &&
            invalid.Stream is null && invalid.UnresolvedReason is not null &&
            shared.Evidence == RoomEvidence.Unresolved && shared.Stream?.Commands.Count == 0 &&
            shared.Storage == reader.ReadSlotRoom(0x100).Storage && !shared.HasPrimaryStructure);
        var alternates = reader.ReadAlternates();
        check("model-alternate-candidates", alternates.Count == 7 &&
            alternates.All(x => x.Evidence == RoomEvidence.AlternateCandidate && !x.HasPrimaryStructure &&
                x.UnresolvedReason is not null && x.Stream is not null) &&
            alternates.Select(x => x.Slot).Distinct().Count() == 7);
        fixture[operands[0] - 1] = 0;
        check("model-alternate-opcode-guard", Reject(() =>
            new NativeDomainReader(new BankedRomReader(fixture)).ReadAlternates()));
        check("model-reward-event-namespaces", reader.ReadReward(799).Code == 0x42 &&
            reader.ReadReward(0).Code == 0 && reader.ReadEvent(799).Code == 0xA3 &&
            reader.ReadEvent(799).TriggerBits == 3 && reader.ReadEvent(799).EffectBits == 5 &&
            Reject(() => reader.ReadReward(800)) && Reject(() => reader.ReadEvent(255)) &&
            Reject(() => reader.ReadEvent(800)));
        var layout = reader.ReadLayout(11);
        check("model-layout-records", layout.Cells.Count == 64 && layout.Cells[0].CandidateSlot is null &&
            layout.Cells[1].CandidateSlot == 0x315 && layout.Cells[2].CandidateSlot is null &&
            layout.Cells[63].X == 7 && layout.Cells[63].Y == 7);
        var handler = reader.ReadHandler(0);
        var disabled = reader.ReadHandler(1);
        check("model-handler-table", handler.Bank == 6 && handler.Address == 0x4123 &&
            !handler.Disabled && !handler.InitInHomeBank && disabled.Disabled && disabled.InitInHomeBank &&
            Reject(() => reader.ReadHandler(251)) && Reject(() => reader.ReadHandler(2)));
        var dialogue = reader.ReadDialogue(0);
        check("model-dialogue-bounds-and-flags", dialogue.Pointer.DataBank == 2 &&
            dialogue.BankFlags == 0x82 && dialogue.ChoiceTerminator &&
            dialogue.Storage == new NativeSpan(2, 0x100, 0x103) &&
            Reject(() => reader.ReadDialogue(1)) && Reject(() => reader.ReadDialogue(688)));
        check("model-sprite-configurations", reader.ReadSprites(0).Slots == new SpriteSlots(1,2,3,4) &&
            reader.ReadSprites(799).Slots == new SpriteSlots(5,6,7,8) &&
            reader.ReadSprites(0).IndexLocation == new NativeAddress(0x20, 0x30DB) &&
            reader.ReadSprites(255).Slots == new SpriteSlots(1,2,3,4) &&
            reader.ReadSprites(256).Slots == new SpriteSlots(5,6,7,8) &&
            reader.ReadSprites(799).Storage == new NativeSpan(0x20, 0x364B, 0x364F) &&
            Reject(() => reader.ReadSprites(800)));
        var ow = reader.ReadOverworld(0xCC, 7);
        check("model-overworld-overlay-context", reader.ReadOverworld(0xCB, 0).Overlay[0] == 0x55 &&
            ow.OverlayStorage.Bank == 0x27 && ow.Overlay.Count == 80 && ow.Overlay[0] == 0x66 &&
            ow.Context == new BackgroundContext(0x11, 7, 0x22, 0x23, 0x4567) &&
            reader.ReadOverworld(0xCD, 7).Context.Tileset == 0x11 &&
            reader.ReadOverworld(0xDC, 7).Context.Tileset == 0x11 &&
            reader.ReadOverworld(0xDD, 7).Context.Tileset == 0x11 &&
            ow.SpecialRoomContextCandidate is null &&
            reader.ReadOverworld(6, 7).SpecialRoomContextCandidate is null &&
            reader.ReadOverworld(7, 7).Context.Tileset == 0x12 &&
            reader.ReadOverworld(7, 7).SpecialRoomContextCandidate ==
                (reader.ReadOverworld(7, 7).Context with { Tileset = 0x13 }) &&
            Reject(() => reader.ReadOverworld(256, 0)));
        bool blocked;
        try { ((IList<byte>)ow.Overlay)[0] = 0; blocked = false; }
        catch (NotSupportedException) { blocked = true; }
        check("model-overlay-ownership", blocked && ow.Overlay[0] == 0x66);
    }

    private static void Require(string name, bool pass, string detail)
    {
        Console.WriteLine(detail);
        if (!pass) throw new InvalidOperationException(name);
        Console.WriteLine("PASS " + name);
    }

    public static int LocalProbe(string path)
    {
        try
        {
            var rom = VerifiedRom.Open(path);
            Console.WriteLine("PASS exact-rom-identity");
            var inv = NativeInventory.Read(rom);
            var primary = inv.Rooms.Where(x => x.HasPrimaryStructure).ToArray();
            var alt = inv.Rooms.Where(x => x.Evidence == RoomEvidence.AlternateCandidate).ToArray();
            var unresolved = inv.Rooms.Where(x => x.Evidence == RoomEvidence.Unresolved).ToArray();
            Require("room-slot-coverage", inv.Slots.Count == 800 && inv.Rooms.Count == 807 &&
                inv.Rooms.Select(x => x.Id).Distinct().Count() == 807 && primary.Length == 789 &&
                alt.Length == 7 && unresolved.Length == 11,
                $"slots={inv.Slots.Count}; primary={primary.Length}; alternate={alt.Length}; unresolved={unresolved.Length}");
            var extra = unresolved.Where(x => x.Slot >= 0x316).ToArray();
            var bad = unresolved.Single(x => x.Slot == 0x2FF);
            Require("unresolved-slot-reconciliation", bad.Stream is null && inv.Slots[0x2FF].Entities.Entities.Count == 1 &&
                extra.Length == 10 && extra.All(x => x.Stream?.Commands.Count == 0 &&
                    inv.Slots[x.Slot].Entities.Entities.Count == 0) &&
                extra.Select(x => x.Storage).Distinct().Count() == 1 &&
                primary.Any(x => x.Group == NativeRoomGroup.IndoorA && x.Storage == extra[0].Storage),
                $"unresolved indoor-B parse={bad.Stream is not null}; color/special candidates={extra.Length}");
            var storage = inv.RoomStorage;
            int aliases = storage.Aliases.Sum(x => x.Records.Count - 1);
            Require("room-storage-reconciliation", storage.DistinctSpans.Count == 782 &&
                storage.Aliases.Count == 10 && aliases == 14 && storage.Overlaps.Count == 0,
                $"room spans={storage.DistinctSpans.Count}; alias groups={storage.Aliases.Count}; repeated={aliases}; overlaps={storage.Overlaps.Count}");
            int[] primaryObjects = primary.GroupBy(x => x.Group).OrderBy(g => g.Key)
                .Select(g => g.Sum(x => x.Stream!.Commands.Count(c => c.Kind != NativeCommandKind.Warp))).ToArray();
            int[] primaryWarps = primary.GroupBy(x => x.Group).OrderBy(g => g.Key)
                .Select(g => g.Sum(x => x.Stream!.Commands.Count(c => c.Kind == NativeCommandKind.Warp))).ToArray();
            int altObjects = alt.Sum(x => x.Stream!.Commands.Count(c => c.Kind != NativeCommandKind.Warp));
            int altWarps = alt.Sum(x => x.Stream!.Commands.Count(c => c.Kind == NativeCommandKind.Warp));
            Require("object-and-warp-counts", primaryObjects.SequenceEqual(new[]{6401,5710,6269,359}) &&
                primaryWarps.SequenceEqual(new[]{114,112,163,2}) && altObjects == 263 && altWarps == 6 &&
                inv.Objects.Count == 19002 && inv.Warps.Count == 397,
                $"primary objects={string.Join(",",primaryObjects)}; primary warps={string.Join(",",primaryWarps)}; alternate objects={altObjects}; alternate warps={altWarps}");
            var edges = inv.Warps.Where(x => x.CandidateSlot.HasValue)
                .Select(x => (x.SourceSlot, Target: x.CandidateSlot!.Value)).ToHashSet();
            int reverse = inv.Warps.Count(x => x.CandidateSlot.HasValue && edges.Contains((x.CandidateSlot.Value, x.SourceSlot)));
            int outside = inv.Warps.Count(x => x.ArrivalX >= 160 || x.ArrivalY >= 128);
            int targets = inv.Warps.Select(x => x.CandidateSlot).Distinct().Count();
            int[] warpKinds = inv.Warps.GroupBy(x => x.TransitionKind).OrderBy(x => x.Key).Select(x => x.Count()).ToArray();
            Require("warp-structural-destinations", inv.Warps.All(x => x.CandidateSlot.HasValue) &&
                targets == 348 && warpKinds.SequenceEqual(new[]{131,214,52}) && reverse == 354 && outside == 9,
                $"targets={targets}; types={string.Join(",",warpKinds)}; reverse candidates={reverse}; outside canvas={outside}");
            var entities = inv.Slots.SelectMany(x => x.Entities.Entities).ToArray();
            var entityIds = entities.Select(x => x.TypeId).Distinct().ToArray();
            Require("entity-structural-coverage", entities.Length == 1752 && entityIds.Length == 211 &&
                inv.Slots.Count(x => x.Entities.Entities.Count != 0) == 654,
                $"entities={entities.Length}; IDs={entityIds.Length}; populated slots={inv.Slots.Count(x => x.Entities.Entities.Count != 0)}");
            int disabled = inv.Handlers.Count(x => x.Disabled);
            int home = inv.Handlers.Count(x => x.InitInHomeBank);
            int dispatch = inv.Handlers.Select(x => (x.Bank,x.Address)).Distinct().Count();
            Require("handler-structural-coverage", inv.Handlers.Count == 251 && disabled == 2 &&
                home == 13 && dispatch == 233 && entityIds.All(x => x < 251),
                $"handlers={inv.Handlers.Count}; disabled={disabled}; distinct addresses={dispatch}; home init={home}");
            var cells = inv.Layouts.SelectMany(x => x.Cells).ToArray();
            int nonzero = cells.Count(x => x.RawRoom != 0);
            Require("layout-structural-coverage", inv.Layouts.Count == 13 && cells.Length == 832 &&
                nonzero == 453 && cells.Count(x => x.CandidateSlot.HasValue) == 453 &&
                inv.Layouts.Count(x => x.Cells.Any(c => c.RawRoom != 0)) == 12,
                $"layouts={inv.Layouts.Count}; cells={cells.Length}; nonzero={nonzero}; resolved candidates={cells.Count(x => x.CandidateSlot.HasValue)}");
            int rewardIds = inv.Slots.Select(x => x.Reward.Code).Distinct().Count();
            int rewardsNonzero = inv.Slots.Count(x => x.Reward.Code != 0);
            Require("reward-structural-coverage", inv.Slots.Count == 800 && rewardIds == 24 && rewardsNonzero == 124,
                $"reward slots={inv.Slots.Count}; distinct codes={rewardIds}; nonzero={rewardsNonzero}");
            int eventIds = inv.Events.Select(x => x.Code).Distinct().Count();
            int eventNonzero = inv.Events.Count(x => x.Code != 0);
            int triggers = inv.Events.Select(x => x.TriggerBits).Distinct().Count();
            int effects = inv.Events.Select(x => x.EffectBits).Distinct().Count();
            Require("event-structural-coverage", inv.Events.Count == 544 && eventIds == 31 &&
                eventNonzero == 167 && triggers == 17 && effects == 7,
                $"events={inv.Events.Count}; distinct codes={eventIds}; nonzero={eventNonzero}; triggers={triggers}; effects={effects}");
            int choices = inv.Dialogues.Count(x => x.ChoiceTerminator);
            int dialogStarts = inv.Dialogues.Select(x => (x.Storage.Bank,x.Storage.Start)).Distinct().Count();
            int dialogBanks = inv.Dialogues.Select(x => x.Storage.Bank).Distinct().Count();
            int highFlags = inv.Dialogues.Count(x => (x.BankFlags & 0x80) != 0);
            Require("dialogue-structural-coverage", inv.Dialogues.Count == 688 && choices == 69 &&
                dialogStarts == 665 && dialogBanks == 5 && highFlags == 186,
                $"dialogues={inv.Dialogues.Count}; choices={choices}; starts={dialogStarts}; banks={dialogBanks}; high flags={highFlags}");
            int spriteConfigs = inv.Slots.Select(x => x.Sprites.Slots).Distinct().Count();
            int spritePairs = inv.Slots.SelectMany(x => x.Entities.Entities.Select(e => (e.TypeId,x.Sprites.Slots))).Distinct().Count();
            Require("sprite-context-coverage", spriteConfigs == 198 && spritePairs == 691,
                $"sprite configurations={spriteConfigs}; entity/configuration pairs={spritePairs}");
            int contexts = inv.Overworld.Select(x => x.Context).Distinct().Count();
            int pairs = inv.Overworld.SelectMany(x => x.Overlay.Select(b => (b,x.Context))).Distinct().Count();
            var overlay = inv.Overworld.SelectMany(x => x.Overlay).ToArray();
            int specialContexts = inv.Overworld.Select(x => x.SpecialRoomContextCandidate ?? x.Context).Distinct().Count();
            int specialPairs = inv.Overworld.SelectMany(x => x.Overlay.Select(b =>
                (b, x.SpecialRoomContextCandidate ?? x.Context))).Distinct().Count();
            Require("overworld-context-coverage", inv.Overworld.Count == 256 && overlay.Length == 20480 &&
                overlay.Distinct().Count() == 239 && contexts == 81 && pairs == 2598 &&
                inv.Overworld.Count(x => x.SpecialRoomContextCandidate is not null) == 1 &&
                inv.Overworld.Single(x => x.SpecialRoomContextCandidate is not null).Slot == 7 &&
                specialContexts == 82 && specialPairs == 2611,
                $"overworld rooms={inv.Overworld.Count}; overlay cells={overlay.Length}; IDs={overlay.Distinct().Count()}; contexts={contexts}; pairs={pairs}; room-07 candidate contexts={specialContexts}; pairs={specialPairs}");
            var ids = inv.Objects.Where(x => x.Key.Variant == "primary").GroupBy(x => x.Id.Group).OrderBy(x => x.Key)
                .Select(g => g.Select(x => x.Id.Value).Distinct().Count()).ToArray();
            Require("object-namespace-coverage", ids.SequenceEqual(new[]{217,158,178,80}),
                $"distinct primary object IDs by group={string.Join(",",ids)}");
            // Compare complete in-memory structural snapshots, without writing or printing game data.
            byte[] first = JsonSerializer.SerializeToUtf8Bytes(inv);
            byte[] second = JsonSerializer.SerializeToUtf8Bytes(NativeInventory.Read(rom));
            Require("deterministic-inventory", first.AsSpan().SequenceEqual(second),
                $"inventory schema={inv.SchemaVersion}; explicitly tracked gaps={inv.Gaps.Count}");
            Require("source-preserved", VerifiedRom.Open(path).Sha256 == rom.Sha256, "source identity unchanged");
            Console.WriteLine("PASS_LOCAL_INVENTORY");
            return 0;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            // Fixed exception type only; no private paths, hashes or ROM contents.
            Console.WriteLine("FAIL local-inventory (" + ex.GetType().Name + ")");
            return 1;
        }
    }
}
