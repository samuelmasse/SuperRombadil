namespace SuperRombadil;

/// <summary>Validated SNES ROM payload and derived metadata bound to an active emulation session.</summary>
[SuperRombadil]
public record SuperRombadilRom(
    string DisplayName,
    string? SourcePath,
    byte[] Bytes,
    SnesHeader Header,
    string Sha256Hex)
{
    public string? Directory => string.IsNullOrWhiteSpace(SourcePath) ? null : Path.GetDirectoryName(SourcePath);

    public static SuperRombadilRom FromBytes(string displayName, string? sourcePath, byte[] bytes, SnesHeader header) =>
        new(displayName, sourcePath, bytes, header, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
}
