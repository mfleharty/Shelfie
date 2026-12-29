using System.Text;

namespace Shelfie.Managers.Tests.Fakes;

/// <summary>The first bytes of each supported Photo file type, enough for the type to be recognised.</summary>
internal static class PhotoFiles
{
    public static byte[] Jpeg => [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, .. "JFIF"u8, 0x00, 0x01];
    public static byte[] Png => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, .. "IHDR"u8];
    public static byte[] WebP => [.. "RIFF"u8, 0x24, 0x00, 0x00, 0x00, .. "WEBP"u8, .. "VP8 "u8];
    public static byte[] Avif => Ftyp("avif", "mif1", "miaf");

    /// <summary>An AVIF file that names 'avif' only among its compatible brands.</summary>
    public static byte[] AvifByCompatibleBrand => Ftyp("mif1", "miaf", "avif");

    public static byte[] Gif => [.. "GIF89a"u8, 0x01, 0x00, 0x01, 0x00];

    public static byte[] Text => Encoding.UTF8.GetBytes("not a photo at all");

    public static Stream Open(byte[] bytes) => new MemoryStream(bytes);

    private static byte[] Ftyp(string major, params string[] compatible)
    {
        var size = 16 + 4 * compatible.Length;
        byte[] header = [0, 0, 0, (byte)size, .. Encoding.ASCII.GetBytes("ftyp" + major), 0, 0, 0, 0];
        return [.. header, .. compatible.SelectMany(Encoding.ASCII.GetBytes), 0, 0, 0, 0];
    }
}
