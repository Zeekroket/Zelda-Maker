using ZeldaMaker.Core;

namespace ZeldaMaker.GameBoy;

// Profile metadata only. Selecting this profile does not validate any ROM.
public static class LinkAwakeningDxProfile
{
    public const string Id = "ladx-us-v1.2";
    public static RoomId DefaultEditorRoom { get; } = new("overworld", 0xA2, "primary");
}
