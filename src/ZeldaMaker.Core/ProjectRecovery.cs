using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZeldaMaker.Core;

public sealed record ProjectRecoveryRecord(int Version,Guid Transaction,Guid ProjectId,string SourceIdentity,
    string Destination,string CandidateDigest,string? PriorDigest);
public sealed record RecoveryOption(string Label,ProjectDocument Document);
public sealed record RecoveryInspection(ProjectRecoveryRecord Record,IReadOnlyList<RecoveryOption> Options);

// Recovery records are local to the selected installed/portable state root.
// Opening a verified candidate makes a new unsaved session, never overwrites
// the current destination or silently applies a transaction.
public static class ProjectRecovery
{
    private static readonly JsonSerializerOptions Options=new()
    {PropertyNamingPolicy=JsonNamingPolicy.CamelCase,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters=true,MaxDepth=4};

    internal static string Root(string root,bool create)
    {
        if(!Path.IsPathFullyQualified(root)) throw new IOException("Recovery root must be absolute.");
        var full=Path.GetFullPath(root);
        // Check existing ancestors before creating owned directories.
        for(var dir=new DirectoryInfo(full);dir is not null;dir=dir.Parent)
            if(dir.Exists&&(dir.Attributes&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Recovery root uses a reparse point.");
        if(create) Directory.CreateDirectory(full);
        if(!Directory.Exists(full)) throw new IOException("No recovery directory exists.");
        return full;
    }

    private static bool Hash(string? hash)=>hash is {Length:64}&&hash.All(Uri.IsHexDigit);

    private static void Validate(ProjectRecoveryRecord r)
    {
        if(r.Version!=1||r.Transaction==Guid.Empty||r.ProjectId==Guid.Empty||
            !Hash(r.SourceIdentity)||!Hash(r.CandidateDigest)||(r.PriorDigest is not null&&!Hash(r.PriorDigest)))
            throw new InvalidDataException("Invalid recovery record.");
        _=ProjectFileStore.SafePath(r.Destination);
    }

    internal static void Record(string root,ProjectRecoveryRecord record)
    {
        Validate(record);
        string directory=Root(root,true);
        string path=Path.Combine(directory,record.Transaction.ToString("N")+".json");
        var bytes=JsonSerializer.SerializeToUtf8Bytes(record,Options);
        using var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        output.Write(bytes);output.Flush(flushToDisk:true);
    }

    public static RecoveryInspection Inspect(string root,string recordPath)
    {
        string directory=Root(root,false);
        string path=Path.GetFullPath(recordPath);
        if(!string.Equals(Path.GetDirectoryName(path),directory,StringComparison.OrdinalIgnoreCase)||
            !Guid.TryParseExact(Path.GetFileNameWithoutExtension(path),"N",out var transaction)||
            !string.Equals(Path.GetExtension(path),".json",StringComparison.OrdinalIgnoreCase)||
            (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Select a recovery record from the active state directory.");
        byte[] recordBytes=ReadBounded(path,16384);
        ProjectRecoveryRecord r;
        try
        {
            r=JsonSerializer.Deserialize<ProjectRecoveryRecord>(recordBytes,Options)
                ??throw new InvalidDataException("Missing recovery record.");
        }
        catch(JsonException ex) {throw new InvalidDataException("Malformed recovery record.",ex);}
        Validate(r);
        if(r.Transaction!=transaction) throw new InvalidDataException("Recovery transaction identity mismatch.");
        var options=new List<RecoveryOption>();
        string stem=r.Destination+"."+transaction.ToString("N");
        Add(r.Destination,r.CandidateDigest,"Current committed candidate");
        Add(stem+".pending",r.CandidateDigest,"Pending saved candidate");
        if(r.PriorDigest is not null)
        {
            Add(stem+".backup",r.PriorDigest,"Previous verified version");
            Add(r.Destination,r.PriorDigest,"Current previous version");
        }
        return new(r,options.AsReadOnly());

        void Add(string candidate,string expected,string label)
        {
            if(!File.Exists(candidate)||(File.GetAttributes(candidate)&FileAttributes.ReparsePoint)!=0) return;
            try
            {
                var bytes=ReadBounded(candidate,ProjectDocumentCodec.MaxBytes);
                if(Convert.ToHexString(SHA256.HashData(bytes))!=expected) return;
                var d=ProjectDocumentCodec.Decode(bytes);
                if(d.ProjectId==r.ProjectId&&d.SourceIdentity==r.SourceIdentity)
                    options.Add(new(label,d));
            }
            catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException)
            { /* Unverified files are never offered for recovery. */ }
        }
    }

    private static byte[] ReadBounded(string path,int max)
    {
        using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(file.Length<=0||file.Length>max) throw new InvalidDataException("Invalid recovery file size.");
        var bytes=new byte[(int)file.Length];file.ReadExactly(bytes);
        if(file.ReadByte()!=-1) throw new IOException("Recovery file changed while reading.");
        return bytes;
    }
}
