namespace ZeldaMaker.Core;

// First-write output only. Existing output, original source and project
// files are never replaced. Windows race/file-identity qualification remains
// required before accepting the full storage contract.
public static class NativeOutputFile
{
    public static string WriteNew(string path,ReadOnlySpan<byte> bytes,string extension)
    {
        if(extension is not(".gbc" or ".ips")||!Path.IsPathFullyQualified(path)||bytes.Length==0)
            throw new IOException("Invalid output destination or payload.");
        string full=Path.GetFullPath(path);
        if(!string.Equals(Path.GetExtension(full),extension,StringComparison.OrdinalIgnoreCase)||
            (OperatingSystem.IsWindows()&&(full.StartsWith(@"\\",StringComparison.Ordinal)||full.AsSpan(2).Contains(':'))))
            throw new IOException("Choose a local output with the expected extension.");
        string directory=Path.GetDirectoryName(full)??throw new IOException("Missing output directory.");
        for(var item=new DirectoryInfo(directory);item is not null;item=item.Parent)
            if(!item.Exists||(item.Attributes&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Output directory is missing or uses a reparse point.");
        if(File.Exists(full)||Directory.Exists(full)) throw new IOException("Output exists; choose a new filename.");
        string stage=full+"."+Guid.NewGuid().ToString("N")+".pending";
        using(var file=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        {
            file.Write(bytes);
            file.Flush(flushToDisk:true);
        }
        byte[] staged=File.ReadAllBytes(stage);
        if(!bytes.SequenceEqual(staged)) throw new IOException("Staged output verification failed.");
        // Atomic new-name commit on the same volume; never overwrite a file
        // created after the initial existence check.
        File.Move(stage,full,overwrite:false);
        using var check=new FileStream(full,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(check.Length!=bytes.Length) throw new IOException("Committed output length differs.");
        var committed=new byte[bytes.Length];check.ReadExactly(committed);
        if(!bytes.SequenceEqual(committed)) throw new IOException("Committed output differs.");
        return full;
    }
}
