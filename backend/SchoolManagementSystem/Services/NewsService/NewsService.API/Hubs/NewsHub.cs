using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace NewsService.API.Hubs;

[Authorize]
public sealed class NewsHub : Hub
{
    private static readonly HashSet<string> AllowedGroups =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "ADMIN",
            "NHAN_SU",
            "PHU_HUYNH",
            "GIAO_VIEN",
            "HOC_SINH"
        };

    public async Task JoinRoleGroup(string role)
    {
        if (string.IsNullOrWhiteSpace(role) ||
            !AllowedGroups.Contains(role))
        {
            throw new HubException("Role group khong hop le.");
        }

        var normalizedRole = role.Trim().ToUpperInvariant();

        // DEBUG: kiểm tra User thực tế bên trong SignalR Hub
        Console.WriteLine("=== HUB USER DEBUG ===");
        Console.WriteLine(
            $"Authenticated={Context.User?.Identity?.IsAuthenticated}");

        Console.WriteLine(
            $"AuthenticationType={Context.User?.Identity?.AuthenticationType}");

        Console.WriteLine(
            $"Name={Context.User?.Identity?.Name}");

        Console.WriteLine(
            $"ClaimCount={Context.User?.Claims.Count() ?? 0}");

        foreach (var claim in Context.User?.Claims ??
                 Enumerable.Empty<System.Security.Claims.Claim>())
        {
            Console.WriteLine(
                $"HUB TYPE={claim.Type} | VALUE={claim.Value}");
        }

        var hasRole = Context.User?.Claims
            .Where(c =>
                c.Type == System.Security.Claims.ClaimTypes.Role ||
                c.Type ==
                    "http://schemas.microsoft.com/ws/2008/06/identity/claims/role")
            .Any(c => string.Equals(
                c.Value,
                normalizedRole,
                StringComparison.OrdinalIgnoreCase)) == true;

        Console.WriteLine($"Requested role={normalizedRole}");
        Console.WriteLine($"Has role={hasRole}");

        if (!hasRole)
        {
            throw new HubException(
                "Khong co quyen tham gia role group nay.");
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            normalizedRole);
    }

    public async Task LeaveRoleGroup(string role)
    {
        if (string.IsNullOrWhiteSpace(role))
            return;

        var normalizedRole = role.Trim().ToUpperInvariant();

        if (!AllowedGroups.Contains(normalizedRole))
            return;

        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            normalizedRole);
    }
}