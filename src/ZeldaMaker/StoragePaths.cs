using System.IO;

namespace ZeldaMaker;

internal sealed record StoragePaths(string Mode, string Root)
{
    internal static StoragePaths Resolve(string applicationDirectory, string localAppData)
    {
        if (!Path.IsPathFullyQualified(applicationDirectory) ||
            !Path.IsPathFullyQualified(localAppData))
            throw new InvalidOperationException("Application and local data roots must be absolute.");

        var root = Path.GetFullPath(applicationDirectory);
        var portable = File.Exists(Path.Combine(root, "portable.flag"));
        var installed = File.Exists(Path.Combine(root, "installed.flag"));
        if (portable && installed)
            throw new InvalidOperationException("Conflicting installation mode markers.");
        return portable
            ? new("portable", root)
            : new("installed", Path.Combine(localAppData, "Zeekroket", "Zelda-Maker"));
    }
}
