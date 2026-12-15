using ZeldaMaker.GameBoy;

internal static class NativeMacroTests
{
    private const int Bank = 0x24;
    private static void Put(byte[] bytes, int offset, params byte[] values) =>
        values.CopyTo(bytes, Bank * BankedRomReader.BankSize + offset);

    private static void Pointer(byte[] bytes, int offset, int target) =>
        Put(bytes, offset, (byte)target, (byte)((target + 0x4000) >> 8));

    private static bool Reject(Action action)
    {
        try { action(); return false; }
        catch (InvalidDataException) { return true; }
        catch (ArgumentException) { return true; }
    }

    public static void Run(Action<string, bool> check)
    {
        // Synthetic instruction framing and invented metatile IDs; no
        // original game tables or graphics are used by regression.
        var fixture = new byte[64 * BankedRomReader.BankSize];
        Put(fixture, 0x3581, 0x21, 0x8B, 0x75);
        Pointer(fixture, 0x358B, 0x1000);
        Put(fixture, 0x1001, 0xC6,0x11);
        Put(fixture, 0x1004, 0xE6,0x0F,0x20,4);
        Put(fixture, 0x1009, 0xD6,0x10);
        Put(fixture, 0x100E, 0x21,0,0xD7,0x19);
        Put(fixture, 0x1028, 0x7D,0x82,0x6F);
        Put(fixture, 0x1109, 0x22);
        Put(fixture, 0x1113, 0x32,0x7D,0xC6,0x10,0x6F);
        Put(fixture, 0x1129, 0x22);
        Put(fixture, 0x113B, 0x77);
        foreach(int offset in new[]{1,11,29,47}) Put(fixture,0x1100+offset,0xFE,0x10);
        foreach(int offset in new[]{25,43}) Put(fixture,0x1100+offset,0xFE,0x8A);
        Put(fixture, 0x101A, 0xCD);
        Pointer(fixture, 0x101B, 0x1100);
        Put(fixture, 0x1022, 0x16, 0xF1);
        Put(fixture, 0x1026, 0x16, 0x0F);
        foreach (var (operand, opcode, value) in new (int, byte, byte)[]
        {
            (4,0x3E,1),(8,0xC6,1),(14,0x3E,3),(18,0xC6,1),
            (32,0x3E,5),(36,0x3E,6),(40,0x3E,7),
            (50,0x3E,8),(54,0x3E,9),(58,0x3E,10)
        }) Put(fixture, 0x1100 + operand - 1, opcode, value);
        for (int i = 1; i < 9; i++)
        {
            int handler = 0x1200 + i * 0x40, offsets = handler + 0x20;
            Pointer(fixture, 0x358B + i * 2, handler);
            Put(fixture, handler, 0xC5,0xCD,0x25,0x76,0x01);
            Pointer(fixture, handler + 5, offsets);
            Put(fixture, handler + 7, 0x11);
            Pointer(fixture, handler + 8, offsets + 3);
            Put(fixture, offsets, 0,0x1F,0xFF,20,21,30,31);
            if (i == 5)
            {
                Put(fixture, handler + 10, 0xF0,0xF8,0xE6,4,0x28,3,0x11);
                Pointer(fixture, handler + 17, offsets + 5);
                Put(fixture, handler + 19, 0xC3,0x82,0x35);
            }
            else Put(fixture, handler + 10, 0xC3,0x82,0x35);
        }
        var definitions = NativeOverworldMacros.Read(new BankedRomReader(fixture));
        check("native-macro-footprints", definitions.Count == 9 &&
            definitions[0].ContextRule == NativeMacroContextRule.UnderlyingObjects &&
            definitions[0].RunStride == 2 && definitions[0].Cells.Count == 4 &&
            definitions[0].Cells[2].MetatileCandidates.SequenceEqual(new byte[] { 5,6,7 }) &&
            definitions[1].ContextRule == NativeMacroContextRule.Fixed &&
            definitions[1].Cells[1].X == -1 && definitions[1].Cells[1].Y == 2 &&
            definitions[5].ContextRule == NativeMacroContextRule.RoomStatus &&
            definitions[5].Cells[1].MetatileCandidates.SequenceEqual(new byte[] { 21,31 }));
        var wrongThreshold=fixture.ToArray();
        Put(wrongThreshold,0x1102,0x11);
        var wrongAddress=fixture.ToArray();
        Put(wrongAddress,0x1002,0x12);
        Put(fixture, 0x1200 + 0x40 + 0x22, 0);
        check("native-macro-malformed", Reject(() => NativeOverworldMacros.Read(new BankedRomReader(fixture)))&&
            Reject(()=>NativeOverworldMacros.Read(new BankedRomReader(wrongAddress)))&&
            Reject(()=>NativeOverworldMacros.Read(new BankedRomReader(wrongThreshold))));
    }
}
