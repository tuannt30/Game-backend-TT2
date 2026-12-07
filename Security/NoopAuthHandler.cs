using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Game_backend_Thithu2.Security;

/// <summary>
/// Scheme rỗng: việc xác thực thật do RealtimeAuthMiddleware đảm nhận.
/// Scheme này chỉ để AuthorizationMiddleware có chỗ challenge/forbid trả 401/403 JSON.
/// </summary>
public class NoopAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public NoopAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        => Task.FromResult(AuthenticateResult.NoResult());

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.ContentType = "application/json; charset=utf-8";
        await Response.WriteAsJsonAsync(new { message = "Bạn cần đăng nhập để thực hiện chức năng này" });
    }

    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        Response.ContentType = "application/json; charset=utf-8";
        await Response.WriteAsJsonAsync(new { message = "Bạn không có quyền thực hiện chức năng này" });
    }
}
