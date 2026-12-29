namespace Shelfie.Managers;

/// <summary>The file types a Photo may be, recognised by their extension and by their first bytes.</summary>
internal static class PhotoFormat
{
    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";
    public const string WebP = "image/webp";
    public const string Avif = "image/avif";

    public const string AllowedExtensions = ".jpeg, .jpg, .jfif, .png, .webp or .avif";

    private static readonly Dictionary<string, string> ByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpeg"] = Jpeg,
        [".jpg"] = Jpeg,
        [".jfif"] = Jpeg,
        [".png"] = Png,
        [".webp"] = WebP,
        [".avif"] = Avif,
    };

    /// <summary>The media type the extension claims, or null when Photos cannot have that extension.</summary>
    public static string? FromExtension(string fileName)
        => ByExtension.GetValueOrDefault(Path.GetExtension(fileName ?? ""));

    /// <summary>The media type the content really is, or null when it is none of the supported types.</summary>
    public static string? Sniff(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return Jpeg;
        if (content.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return Png;
        if (content.Length >= 12 && content[..4].SequenceEqual("RIFF"u8) && content[8..12].SequenceEqual("WEBP"u8)) return WebP;
        if (IsAvif(content)) return Avif;
        return null;
    }

    // An AVIF file is an ISO media file whose leading 'ftyp' box names the 'avif' or 'avis' brand,
    // either as its major brand or among its compatible brands.
    private static bool IsAvif(ReadOnlySpan<byte> content)
    {
        if (content.Length < 16 || !content[4..8].SequenceEqual("ftyp"u8)) return false;
        var boxSize = (int)Math.Min((uint)(content[0] << 24 | content[1] << 16 | content[2] << 8 | content[3]), (uint)content.Length);
        if (IsAvifBrand(content[8..12])) return true;
        for (var i = 16; i + 4 <= boxSize; i += 4)
            if (IsAvifBrand(content[i..(i + 4)])) return true;
        return false;
    }

    private static bool IsAvifBrand(ReadOnlySpan<byte> brand) => brand.SequenceEqual("avif"u8) || brand.SequenceEqual("avis"u8);
}
