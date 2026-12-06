using System.Security.Cryptography;

namespace ZeldaMaker.GameBoy;

// An immutable snapshot of the exact supported original dump. The published
// SHA-1 and CRC are format identification, not signatures or trust assertions.
public sealed class VerifiedRom
{
    public const int Size = 0x100000;
    private const string ReferenceSha1 = "1C091225688D966928CC74336DBEF2E07D12A47C";
    private const uint ReferenceCrc32 = 0x06887A34;
    public string Sha256 { get; }
    public BankedRomReader Reader { get; }

    private VerifiedRom(byte[] owned)
    {
        Sha256 = Convert.ToHexString(SHA256.HashData(owned));
        Reader = new BankedRomReader(owned);
    }

    public static VerifiedRom Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length != Size)
            throw new InvalidDataException("Expected an unheadered 1 MiB original ROM.");
        var bytes = new byte[Size];
        file.ReadExactly(bytes);
        if (file.ReadByte() != -1)
            throw new InvalidDataException("ROM length changed while reading.");
        return Verify(bytes);
    }

    public static VerifiedRom Verify(ReadOnlySpan<byte> source)
    {
        if (source.Length != Size)
            throw new InvalidDataException("Expected an unheadered 1 MiB original ROM.");
        var owned = source.ToArray();
        if (owned[0x14C] != 2 || owned[0x148] != 5)
            throw new InvalidDataException("Unsupported ROM revision or size header.");
        int headerCheck = 0;
        for (int i = 0x134; i <= 0x14C; i++)
            headerCheck = (headerCheck - owned[i] - 1) & 0xFF;
        if (headerCheck != owned[0x14D])
            throw new InvalidDataException("Invalid ROM header checksum.");
        if (!string.Equals(Convert.ToHexString(SHA1.HashData(owned)), ReferenceSha1, StringComparison.Ordinal) ||
            ComputeCrc32(owned) != ReferenceCrc32)
            throw new InvalidDataException("ROM does not match the supported original US v1.2 fingerprint.");
        return new VerifiedRom(owned);
    }

    private static uint ComputeCrc32(ReadOnlySpan<byte> bytes)
    {
        uint crc = uint.MaxValue;
        foreach (byte value in bytes)
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xEDB88320u : 0u);
        }
        return ~crc;
    }
}
