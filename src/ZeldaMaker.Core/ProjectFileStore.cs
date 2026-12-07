using System.Security.Cryptography;

namespace ZeldaMaker.Core;

public sealed record OpenProjectFile(string Path,ProjectDocument Document,string Digest);
public sealed record ProjectSaveResult(OpenProjectFile File,string? BackupPath);

// Staged local project transactions. Never overwrite an unrecognized file.
// Owned lock coordinates cooperating writers; external non-cooperating
// namespace races still require Windows file-identity qualification.
public static class ProjectFileStore
{
    public static string SafePath(string path)
    {
        if(!System.IO.Path.IsPathFullyQualified(path))
            throw new IOException("Project path must be absolute.");
        var full=System.IO.Path.GetFullPath(path);
        if(!string.Equals(System.IO.Path.GetExtension(full),".zmp",StringComparison.OrdinalIgnoreCase))
            throw new IOException("Expected a .zmp project path.");
        if(OperatingSystem.IsWindows() &&
            (full.StartsWith(@"\\",StringComparison.Ordinal)||full.AsSpan(2).Contains(':')))
            throw new IOException("Network, device and alternate-stream paths are unsupported.");
        var directory=System.IO.Path.GetDirectoryName(full)??throw new IOException("Missing project directory.");
        for(var item=new DirectoryInfo(directory);item is not null;item=item.Parent)
        {
            if(!item.Exists||(item.Attributes&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Project directory is missing or uses a reparse point.");
        }
        if(File.Exists(full)&&(File.GetAttributes(full)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Project file uses a reparse point.");
        return full;
    }

    private static string Digest(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes));

    private static byte[] ReadBytes(string path)
    {
        using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(stream.Length<=0||stream.Length>ProjectDocumentCodec.MaxBytes)
            throw new InvalidDataException("Invalid project size.");
        var bytes=new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        if(stream.ReadByte()!=-1) throw new IOException("Project changed while reading.");
        return bytes;
    }

    public static OpenProjectFile Open(string path)
    {
        var full=SafePath(path);
        var bytes=ReadBytes(full);
        return new(full,ProjectDocumentCodec.Decode(bytes),Digest(bytes));
    }

    public static ProjectSaveResult Save(string path,ProjectDocument document,OpenProjectFile? baseline,string? recoveryRoot=null)
    {
        var full=SafePath(path);
        if(baseline is not null && (!string.Equals(full,baseline.Path,
            OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal)||
            baseline.Document.ProjectId!=document.ProjectId))
            throw new IOException("Project baseline does not belong to this destination.");
        var bytes=ProjectDocumentCodec.Encode(document);
        // Keep the lock filename stable; an exclusive handle, not filename
        // existence, determines whether a cooperating writer is active.
        string lockPath=full+".lock";
        if(File.Exists(lockPath)&&(File.GetAttributes(lockPath)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Invalid project lock.");
        using var held=new FileStream(lockPath,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        Guid transaction=Guid.NewGuid();
        string suffix=transaction.ToString("N");
        string stage=full+"."+suffix+".pending";
        string backup=full+"."+suffix+".backup";
        if(baseline is null)
        {
            if(File.Exists(full)||Directory.Exists(full)) throw new IOException("Destination already exists; choose a new project filename.");
        }
        else
        {
            var current=Open(full);
            if(current.Digest!=baseline.Digest||current.Document.ProjectId!=document.ProjectId)
                throw new IOException("Project was changed outside this session; use Save As.");
        }
        if(recoveryRoot is not null)
            ProjectRecovery.Record(recoveryRoot,new ProjectRecoveryRecord(1,transaction,document.ProjectId,
                document.SourceIdentity,full,Digest(bytes),baseline?.Digest));
        // Retain owned stage/backup on failure, never delete unknown files.
        using(var output=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        {
            output.Write(bytes);
            output.Flush(flushToDisk:true);
        }
        var staged=ReadBytes(stage);
        _=ProjectDocumentCodec.Decode(staged);
        if(!bytes.AsSpan().SequenceEqual(staged)) throw new IOException("Staged project verification failed.");
        _=SafePath(full);
        if(baseline is null) File.Move(stage,full,overwrite:false);
        else
        {
            if(Open(full).Digest!=baseline.Digest)
                throw new IOException("Project changed before commit; pending candidate retained.");
            File.Replace(stage,full,backup,ignoreMetadataErrors:false);
            if(Digest(ReadBytes(backup))!=baseline.Digest)
                throw new IOException("External change during replacement; prior file retained as backup. Inspect both files.");
        }
        var committed=Open(full);
        if(committed.Digest!=Digest(bytes)) throw new IOException("Committed project verification failed.");
        return new(committed,baseline is null?null:backup);
    }
}
