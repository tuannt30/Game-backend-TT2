using System.Security.Claims;
using Game_backend_Thithu2.Data;
using Microsoft.EntityFrameworkCore;

namespace Game_backend_Thithu2.Security;

/// <summary>
/// Đọc JWT từ HttpOnly cookie (fallback header Bearer), xác thực chữ ký,
/// sau đó kiểm tra real-time trong CSDL: IsLocked, TokenVersion, Role.
/// </summary>
public class RealtimeAuthMiddleware
{
    public const string CookieName = "access_token";

    private readonly RequestDelegate _next;

    public RealtimeAuthMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, AppDbContext db, JwtTokenService jwt)
    {
        var token = context.Request.Cookies[CookieName];

        if (string.IsNullOrEmpty(token))
        {
            var authHeader = context.Request.Headers.Authorization.ToString();
            if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                token = authHeader["Bearer ".Length..].Trim();
        }

        if (string.IsNullOrEmpty(token))
        {
            await _next(context);
            return;
        }

        var principal = JwtTokenService.ValidateToken(token, jwt.BuildValidationParameters());
        var playerIdClaim = principal?.FindFirst("playerId")?.Value;

        if (principal == null || !int.TryParse(playerIdClaim, out var playerId))
        {
            await _next(context);
            return;
        }

        var dbPlayer = await db.Players
            .AsNoTracking()
            .Where(p => p.PlayerId == playerId)
            .Select(p => new { p.IsLocked, p.Role, p.TokenVersion, p.Username })
            .FirstOrDefaultAsync();

        if (dbPlayer == null)
        {
            await _next(context);
            return;
        }

        var tokenVersionClaim = principal.FindFirst("tokenVersion")?.Value;
        int.TryParse(tokenVersionClaim, out var tokenVersion);

        // Chỉ login/register bỏ qua kiểm tra lock/version để người dùng còn đăng nhập lại được.
        var isAuthRoute = context.Request.Path.StartsWithSegments("/api/auth/login")
            || context.Request.Path.StartsWithSegments("/api/auth/register");

        if (dbPlayer.IsLocked)
        {
            if (isAuthRoute)
            {
                await _next(context);
                return;
            }
            await WriteError(context, StatusCodes.Status401Unauthorized, "Tài khoản đã bị khóa");
            return;
        }

        if (tokenVersion != dbPlayer.TokenVersion)
        {
            if (isAuthRoute)
            {
                await _next(context);
                return;
            }
            await WriteError(context, StatusCodes.Status401Unauthorized, "Phiên đăng nhập đã hết hạn hoặc không hợp lệ");
            return;
        }

        // Dựng Identity với Role đọc từ CSDL (real-time, không tin claim trong token cũ).
        var identity = new ClaimsIdentity("JwtCookie");
        identity.AddClaim(new Claim("playerId", playerId.ToString()));
        identity.AddClaim(new Claim(ClaimTypes.Name, dbPlayer.Username));
        identity.AddClaim(new Claim(ClaimTypes.Role, dbPlayer.Role));

        context.User = new ClaimsPrincipal(identity);

        await _next(context);
    }

    private static async Task WriteError(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new { message });
    }
}
