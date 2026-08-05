using SP2026.Infrastructure.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace SP2026.Infrastructure.Utils;

public class UserUtil
{
    public static string GetInfo(ClaimsPrincipal user)
    {
        if (user?.Identity?.IsAuthenticated == true)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub)
                         ?? "Unknown";

            string userName = user.FindFirst(JwtRegisteredClaimNames.Name)?.Value
                          ?? user.FindFirst(ClaimTypes.Name)?.Value
                          ?? "Unknown";
            
            
            return $"UserId: {userId}, UserName: {userName}";
        }
        return "Anonymous";
    }

    public static string GetUsername(ClaimsPrincipal user)
    {
        string userName = user.FindFirst(JwtRegisteredClaimNames.Name)?.Value
                          ?? user.FindFirst(ClaimTypes.Name)?.Value
                          ?? "Unknown";

        return userName;
    }
}
