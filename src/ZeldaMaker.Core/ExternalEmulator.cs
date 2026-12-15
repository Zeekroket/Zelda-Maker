using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZeldaMaker.Core;

public sealed record EmulatorConfiguration(int SchemaVersion,string Executable,string Sha256);
public sealed record PlayableCandidate(string Path,string Sha256);

// Explicitly selected local executable, not an embedded emulator or sandbox.
// A measured identity detects changes; it is not a provenance signature.
public static class ExternalEmulator
{
    private static readonly JsonSerializerOptions Options=new()
    {
        PropertyNamingPolicy=JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters=true,MaxDepth=4
    };

    private static string LocalFile(string path,string extension)
    {
        if(string.IsNullOrWhiteSpace(path)||!Path.IsPathFullyQualified(path))
            throw new IOException("Select an absolute local file.");
        string full=Path.GetFullPath(path);
        if(!string.Equals(Path.GetExtension(full),extension,StringComparison.OrdinalIgnoreCase)||
            (OperatingSystem.IsWindows()&&(full.StartsWith(@"\\",StringComparison.Ordinal)||full.AsSpan(2).Contains(':'))))
            throw new IOException("Unsupported local file path.");
        for(var dir=new DirectoryInfo(Path.GetDirectoryName(full)!);dir is not null;dir=dir.Parent)
            if(!dir.Exists||(dir.Attributes&FileAttributes.ReparsePoint)!=0)
                throw new IOException("File directory is missing or uses a reparse point.");
        if(!File.Exists(full)||(File.GetAttributes(full)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("File is missing or uses a reparse point.");
        return full;
    }

    private static string HashFile(string path,long maximum)
    {
        using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(file.Length<=0||file.Length>maximum) throw new InvalidDataException("Unexpected file length.");
        return Convert.ToHexString(SHA256.HashData(file));
    }

    private static bool Hash(string? value)=>value is {Length:64}&&value.All(Uri.IsHexDigit);

    public static EmulatorConfiguration Configure(string executable)
    {
        string full=LocalFile(executable,".exe");
        // The maintainer selects the actual existing Windows executable.
        using(var file=new FileStream(full,FileMode.Open,FileAccess.Read,FileShare.Read))
            if(file.ReadByte()!='M'||file.ReadByte()!='Z')
                throw new InvalidDataException("Expected a Windows executable.");
        return new(1,full,HashFile(full,256L*1024*1024));
    }

    private static void Validate(EmulatorConfiguration config)
    {
        if(config is null||config.SchemaVersion!=1||!Hash(config.Sha256)||
            string.IsNullOrWhiteSpace(config.Executable)||!Path.IsPathFullyQualified(config.Executable)||
            !string.Equals(Path.GetExtension(config.Executable),".exe",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Unsupported emulator settings.");
    }

    private static string SettingsPath(string root,bool create)
    {
        if(!Path.IsPathFullyQualified(root)) throw new IOException("State root must be absolute.");
        string directory=Path.Combine(Path.GetFullPath(root),"data");
        for(var dir=new DirectoryInfo(directory);dir is not null;dir=dir.Parent)
            if(dir.Exists&&(dir.Attributes&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Settings directory uses a reparse point.");
        if(create) Directory.CreateDirectory(directory);
        return Path.Combine(directory,"settings.json");
    }

    private static byte[] ReadSettings(string path)
    {
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Settings file uses a reparse point.");
        using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(file.Length<=0||file.Length>16384) throw new InvalidDataException("Invalid settings size.");
        var bytes=new byte[(int)file.Length];file.ReadExactly(bytes);
        if(file.ReadByte()!=-1) throw new IOException("Settings changed while reading.");
        return bytes;
    }

    private static EmulatorConfiguration Decode(byte[] bytes)
    {
        try
        {
            using var json=JsonDocument.Parse(bytes,new JsonDocumentOptions{MaxDepth=4});
            if(json.RootElement.ValueKind!=JsonValueKind.Object||
                json.RootElement.EnumerateObject().Select(p=>p.Name).Distinct(StringComparer.Ordinal).Count()!=
                json.RootElement.EnumerateObject().Count())
                throw new InvalidDataException("Invalid or duplicate settings properties.");
            var config=json.RootElement.Deserialize<EmulatorConfiguration>(Options)
                ??throw new InvalidDataException("Missing emulator configuration.");
            Validate(config);return config;
        }
        catch(JsonException ex) {throw new InvalidDataException("Invalid emulator settings.",ex);}
    }

    public static EmulatorConfiguration? Load(string root)
    {
        string path=SettingsPath(root,false);
        return File.Exists(path)?Decode(ReadSettings(path)):null;
    }

    public static void Save(string root,EmulatorConfiguration config)
    {
        Validate(config);
        if(Configure(config.Executable)!=config) throw new IOException("Selected executable changed.");
        string path=SettingsPath(root,true),lockPath=path+".lock";
        if(File.Exists(lockPath)&&(File.GetAttributes(lockPath)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Settings lock uses a reparse point.");
        using var held=new FileStream(lockPath,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        byte[]? prior=File.Exists(path)?ReadSettings(path):null;
        if(prior is not null) _=Decode(prior);
        var bytes=JsonSerializer.SerializeToUtf8Bytes(config,Options);
        string stem=path+"."+Guid.NewGuid().ToString("N");
        string stage=stem+".pending";
        using(var file=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        {file.Write(bytes);file.Flush(flushToDisk:true);}
        if(!ReadSettings(stage).SequenceEqual(bytes)) throw new IOException("Settings staging failed.");
        _=Decode(bytes);
        if(prior is null) File.Move(stage,path,overwrite:false);
        else
        {
            if(!ReadSettings(path).SequenceEqual(prior)) throw new IOException("Settings changed before commit.");
            File.Replace(stage,path,stem+".backup",ignoreMetadataErrors:false);
            if(!ReadSettings(stem+".backup").SequenceEqual(prior))
                throw new IOException("Settings changed during commit; backup retained.");
        }
        if(!ReadSettings(path).SequenceEqual(bytes)) throw new IOException("Settings verification failed.");
    }

    public static PlayableCandidate CaptureCandidate(string path)
    {
        string full=LocalFile(path,".gbc");
        if(new FileInfo(full).Length!=1048576) throw new InvalidDataException("Expected a 1 MiB ROM candidate.");
        return new(full,HashFile(full,1048576));
    }

    public static ProcessStartInfo Prepare(EmulatorConfiguration configuration,PlayableCandidate candidate)
    {
        Validate(configuration);
        if(Configure(configuration.Executable)!=configuration)
            throw new IOException("SameBoy executable changed; explicitly reconfigure it.");
        if(CaptureCandidate(candidate.Path)!=candidate)
            throw new IOException("Built ROM changed; rebuild before playing.");
        var info=new ProcessStartInfo
        {
            FileName=configuration.Executable,
            WorkingDirectory=Path.GetDirectoryName(configuration.Executable)!,
            UseShellExecute=false
        };
        info.ArgumentList.Add(candidate.Path);
        return info;
    }
}
