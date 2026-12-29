namespace Shelfie.Contracts.Models;

/// <summary>The file content of a Photo and the media type to serve it with.</summary>
public sealed record PhotoContent(string ContentType, byte[] Bytes);
