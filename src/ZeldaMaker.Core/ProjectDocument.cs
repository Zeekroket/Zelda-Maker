using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZeldaMaker.Core;

// Only product-owned logical records and local source locator are persisted.
// Never serialize game bytes, graphics, arbitrary runtime types or commands.
public sealed record ProjectDocument(int SchemaVersion,string Profile,string Name,
    string SourceIdentity,string SourcePath,Guid ProjectId,ProjectRoom Room,int Page,int Zoom,bool Grid,
    IReadOnlyList<ProjectPlacement> Placements);
public sealed record ProjectRoom(string Map,int Room,string Variant);
public sealed record ProjectPlacement(Guid Id,string Asset,ProjectRoom Room,int X,int Y);

public static class ProjectDocumentCodec
{
    public const int Version=1;
    public const int MaxBytes=8*1024*1024;
    private static readonly JsonSerializerOptions Options=new()
    {
        PropertyNamingPolicy=JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters=true,
        MaxDepth=12,
        WriteIndented=true
    };

    private static bool ValidRoom(ProjectRoom? room) => room is not null &&
        room.Map=="overworld" && (uint)room.Room<256 &&
        room.Variant is "primary" or "alternate-candidate";

    public static void Validate(ProjectDocument d)
    {
        if(d is null || d.SchemaVersion!=Version || d.Profile!="ladx-us-v1.2" ||
            string.IsNullOrWhiteSpace(d.Name)||d.Name.Length>256 ||
            d.SourceIdentity is null||d.SourceIdentity.Length!=64||!d.SourceIdentity.All(Uri.IsHexDigit)||
            string.IsNullOrWhiteSpace(d.SourcePath)||d.SourcePath.Length>4096||
            !Path.IsPathFullyQualified(d.SourcePath)||d.ProjectId==Guid.Empty||
            !ValidRoom(d.Room)||d.Page is not(0 or 0x40 or 0x80 or 0xC0)||
            d.Zoom is <1 or >4||d.Placements is null||d.Placements.Count>20960)
            throw new InvalidDataException("Unsupported or malformed project document.");
        var ids=new HashSet<Guid>();
        foreach(var p in d.Placements)
        {
            if(p is null||p.Id==Guid.Empty||!ids.Add(p.Id)||string.IsNullOrWhiteSpace(p.Asset)||
                p.Asset.Length>256||!p.Asset.StartsWith("ladx-us-v1.2/overworld/",StringComparison.Ordinal)||
                !ValidRoom(p.Room)||(uint)p.X>=10||(uint)p.Y>=8)
                throw new InvalidDataException("Invalid logical project placement.");
        }
    }

    private static void RejectDuplicateProperties(JsonElement element)
    {
        if(element.ValueKind==JsonValueKind.Object)
        {
            var names=new HashSet<string>(StringComparer.Ordinal);
            foreach(var p in element.EnumerateObject())
            {
                if(!names.Add(p.Name)) throw new InvalidDataException("Duplicate project property.");
                RejectDuplicateProperties(p.Value);
            }
        }
        else if(element.ValueKind==JsonValueKind.Array)
            foreach(var item in element.EnumerateArray()) RejectDuplicateProperties(item);
    }

    public static ProjectDocument Decode(ReadOnlyMemory<byte> bytes)
    {
        if(bytes.Length==0||bytes.Length>MaxBytes) throw new InvalidDataException("Invalid project length.");
        try
        {
            using var json=JsonDocument.Parse(bytes,new JsonDocumentOptions{MaxDepth=12});
            RejectDuplicateProperties(json.RootElement);
            var d=json.RootElement.Deserialize<ProjectDocument>(Options)
                ??throw new InvalidDataException("Missing project.");
            Validate(d);
            return d with { Placements=Array.AsReadOnly(d.Placements.ToArray()) };
        }
        catch(JsonException ex) { throw new InvalidDataException("Invalid project JSON.",ex); }
    }

    public static byte[] Encode(ProjectDocument d)
    {
        Validate(d);
        var bytes=JsonSerializer.SerializeToUtf8Bytes(d with
        {Placements=d.Placements.OrderBy(p=>p.Id).ToArray()},Options);
        if(bytes.Length>MaxBytes) throw new InvalidDataException("Project exceeds supported length.");
        return bytes;
    }

    public static ProjectState Restore(ProjectDocument d)
    {
        Validate(d);
        return new ProjectState(new ProjectId(d.ProjectId),d.Placements.Select(p=>new Placement(
            new PlacementId(p.Id),new AssetId(p.Asset),new RoomId(p.Room.Map,p.Room.Room,p.Room.Variant),
            new Cell(p.X,p.Y))));
    }

    public static ProjectDocument Capture(WorkspaceProject project,string sourcePath,int page,int zoom,bool grid)
    {
        static ProjectRoom Room(RoomId r)=>new(r.Map,r.Room,r.Variant);
        return new(Version,"ladx-us-v1.2",project.Name,project.SourceIdentity,sourcePath,
            project.Session.State.Id.Value,Room(project.Session.CurrentRoom),page,zoom,grid,
            project.Session.State.Placements.Values.Select(p=>new ProjectPlacement(
                p.Id.Value,p.Asset.Value,Room(p.Room),p.Anchor.X,p.Anchor.Y)).ToArray());
    }
}
