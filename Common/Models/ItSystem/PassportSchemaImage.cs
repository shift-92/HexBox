namespace Common.Models.ItSystem;

public sealed record PassportSchemaImage(string? Version, string? Source, bool Deleted = false)
{
    public const int MaxBytes = 5 * 1024 * 1024;

    public static string? MediaType(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 45 && bytes.StartsWith((ReadOnlySpan<byte>)[137, 80, 78, 71, 13, 10, 26, 10]) &&
            bytes.Slice(12, 4).SequenceEqual("IHDR"u8) && bytes[^8..^4].SequenceEqual("IEND"u8)) return "image/png";
        if (bytes.Length >= 4 && bytes is [0xff, 0xd8, 0xff, .., 0xff, 0xd9]) return "image/jpeg";
        return null;
    }
}

public sealed record PassportSchemaChange(string? ExpectedVersion, byte[]? Image, Guid ActionId, long ExpectedSequence = 0);
