using System.Security.Claims;

namespace Module.User.PublicAPI.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetParentId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(value, out var parentId)
            ? parentId
            : Guid.Empty;
    }
}
