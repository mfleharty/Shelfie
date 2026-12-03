namespace Shelfie.API;

/// <summary>
/// The fake "pick a user" login. The caller identifies itself with the <c>X-Shelfie-User</c> header
/// carrying a User id. There is no password and no security: demo only.
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor http)
{
    public const string HeaderName = "X-Shelfie-User";

    public Guid RequireId()
    {
        var value = http.HttpContext?.Request.Headers[HeaderName].ToString();
        if (Guid.TryParse(value, out var id)) return id;
        throw new UnauthorizedAccessException($"Send a User id in the {HeaderName} header.");
    }
}
