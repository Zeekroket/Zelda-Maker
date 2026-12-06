using ZeldaMaker.Core;

namespace ZeldaMaker.GameBoy;

public enum NativeRoomGroup { Overworld, IndoorA, IndoorB, ColorOrSpecial }
public enum RoomEvidence { Primary, AlternateCandidate, Unresolved }
public enum NativeDomain { Room, Entity, Object, Warp, Reward, Event, Dialogue, Handler, Layout, Overlay, SpriteSlots }
public sealed record NativeAddress(int Bank, int Offset);
public sealed record NativePointer(NativeAddress Location, int DataBank, ushort Address);
public sealed record NativeSpan
{
    public int Bank { get; }
    public int Start { get; }
    public int EndExclusive { get; }
    public NativeSpan(int bank, int start, int endExclusive)
    {
        if (bank < 0 || bank >= 64 || start < 0 || endExclusive <= start ||
            endExclusive > BankedRomReader.BankSize)
            throw new InvalidDataException("Invalid native storage span.");
        Bank = bank; Start = start; EndExclusive = endExclusive;
    }
    public bool Overlaps(NativeSpan other) =>
        Bank == other.Bank && Start < other.EndExclusive && other.Start < EndExclusive;
}

public sealed record NativeRecordKey(NativeDomain Domain, int Slot, string Variant, int Ordinal = 0);
public sealed record NativeObjectId(NativeRoomGroup Group, byte Value);
public sealed record NativeObjectBinding(NativeRecordKey Key, NativeObjectId Id, NativeCommand Command);
public sealed record NativeRoomRecord(int Slot, RoomId Id, NativeRoomGroup Group, RoomEvidence Evidence,
    NativePointer Pointer, NativeRoomStream? Stream, string? UnresolvedReason)
{
    public NativeSpan? Storage => Stream is null ? null : new(Stream.Bank, Stream.Start, Stream.EndExclusive);
    // Primary denotes structural evidence, not proof of a playable context.
    public bool HasPrimaryStructure => Evidence == RoomEvidence.Primary;
}
public sealed record NativeStorageUse(NativeRecordKey Key, NativeSpan Span);
public sealed record NativeAlias(NativeSpan Span, IReadOnlyList<NativeRecordKey> Records);
public sealed record NativeOverlap(NativeSpan First, NativeSpan Second);
public sealed record NativeStorageAudit(IReadOnlyList<NativeSpan> DistinctSpans,
    IReadOnlyList<NativeAlias> Aliases, IReadOnlyList<NativeOverlap> Overlaps);

public sealed record SpriteSlots(byte A, byte B, byte C, byte D);
public sealed record NativeSpriteBinding(NativeAddress IndexLocation, NativeSpan Storage, SpriteSlots Slots);
public sealed record NativeReward(int Slot, NativeAddress Location, byte Code);
public sealed record NativeEvent(int Slot, NativeAddress Location, byte Code)
{
    public int TriggerBits => Code & 0x1F;
    public int EffectBits => Code >> 5;
}
public sealed record NativeSlot(int Slot, NativeRoomRecord Room, NativePointer EntityPointer,
    NativeEntityStream Entities, NativeReward Reward, NativeSpriteBinding Sprites);
public sealed record NativeHandler(int Id, NativeAddress DispatchLocation, byte Bank, ushort Address,
    NativeAddress InitLocation, ushort InitAddress)
{
    public bool Disabled => Bank == 0 && Address == 0;
    public bool InitInHomeBank => InitAddress < 0x4000;
}
public sealed record NativeDialogue(int Id, NativeAddress BankLocation, NativePointer Pointer,
    byte BankFlags, NativeSpan Storage, byte Terminator)
{
    public bool ChoiceTerminator => Terminator == 0xFE;
}
public sealed record NativeMapContext(int LayoutIndex, int MapId, NativeRoomGroup Group, string Variant);
public sealed record NativeMapCell(int X, int Y, byte RawRoom, int? CandidateSlot);
public sealed record NativeLayout(NativeMapContext Context, NativeSpan Storage, IReadOnlyList<NativeMapCell> Cells);
public sealed record NativeWarp(NativeRecordKey Key, int SourceSlot, NativeCommand Command,
    int? CandidateSlot, byte RawMap, int TransitionKind, byte ArrivalX, byte ArrivalY);
public sealed record BackgroundContext(byte Tileset, byte Animation, byte Palette, byte AttributeBank,
    ushort AttributeAddress);
public sealed record NativeOverworld(int Slot, NativeSpan OverlayStorage, IReadOnlyList<byte> Overlay,
    BackgroundContext Context, BackgroundContext? SpecialRoomContextCandidate);
public sealed record NativeGap(string Domain, string Reason, string NextVerification);

public static class NativeModelRules
{
    public static NativeRoomGroup GroupOf(int slot)
    {
        if (slot < 0 || slot >= LadxReader.EntitySlotCount)
            throw new InvalidDataException("Invalid native room slot.");
        return (NativeRoomGroup)(slot >> 8);
    }

    public static RoomId RoomIdentity(int slot, RoomEvidence evidence)
    {
        var group = GroupOf(slot);
        string map = group switch
        {
            NativeRoomGroup.Overworld => "overworld",
            NativeRoomGroup.IndoorA => "indoor-a",
            NativeRoomGroup.IndoorB => "indoor-b",
            _ => "color-or-special"
        };
        string variant = evidence switch
        {
            RoomEvidence.Primary => "primary",
            RoomEvidence.AlternateCandidate => "alternate-candidate",
            RoomEvidence.Unresolved => "unresolved",
            _ => throw new InvalidDataException("Invalid room evidence.")
        };
        return new RoomId(map, slot & 0xFF, variant);
    }

    public static NativeRoomGroup IndoorGroup(int map)
    {
        if (map < 0 || map > 255) throw new InvalidDataException("Invalid native map ID.");
        return map == 0xFF ? NativeRoomGroup.ColorOrSpecial :
            map >= 0x06 && map < 0x1A ? NativeRoomGroup.IndoorB : NativeRoomGroup.IndoorA;
    }

    public static int? WarpTarget(int kind, byte map, byte room)
    {
        if (kind < 0 || kind > 2) return null;
        int slot = kind == 0 ? room : ((int)IndoorGroup(map) << 8) | room;
        return LadxReader.IsPrimaryRoomSlot(slot) ? slot : null;
    }

    public static NativeMapContext MapContext(int layout)
    {
        if (layout < 0 || layout >= 13) throw new InvalidDataException("Invalid native layout index.");
        int map = layout == 11 ? 0xFF : layout;
        return new NativeMapContext(layout, map, IndoorGroup(map),
            layout == 12 ? "collapsed-candidate" : "native-layout");
    }

    public static int? LayoutTarget(NativeMapContext context, byte room)
    {
        // Zero can mean empty or room zero; do not resolve without contextual evidence.
        if (room == 0) return null;
        int slot = ((int)context.Group << 8) | room;
        return LadxReader.IsPrimaryRoomSlot(slot) ? slot : null;
    }

    public static NativeObjectId ObjectId(NativeRoomGroup group, NativeCommand command)
    {
        if (command.Kind == NativeCommandKind.Warp)
            throw new InvalidDataException("Warp has a separate native namespace.");
        return new NativeObjectId(group, command.Kind == NativeCommandKind.Object
            ? command.Operand1 : command.Operand2);
    }

    public static NativeStorageAudit Audit(IEnumerable<NativeStorageUse> uses)
    {
        var groups = uses.GroupBy(x => x.Span).OrderBy(g => g.Key.Bank)
            .ThenBy(g => g.Key.Start).ThenBy(g => g.Key.EndExclusive).ToArray();
        var spans = groups.Select(g => g.Key).ToList();
        var aliases = groups.Where(g => g.Count() > 1)
            .Select(g => new NativeAlias(g.Key, g.Select(x => x.Key).ToList().AsReadOnly())).ToList();
        var overlaps = new List<NativeOverlap>();
        for (int i = 0; i < spans.Count; i++)
            for (int j = i + 1; j < spans.Count && spans[j].Bank == spans[i].Bank &&
                spans[j].Start < spans[i].EndExclusive; j++)
                if (spans[i].Overlaps(spans[j])) overlaps.Add(new(spans[i], spans[j]));
        return new(spans.AsReadOnly(), aliases.AsReadOnly(), overlaps.AsReadOnly());
    }
}
