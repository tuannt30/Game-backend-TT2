using Game_backend_Thithu2.DTOs;
using Game_backend_Thithu2.Security;
using Game_backend_Thithu2.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Game_backend_Thithu2.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    private int CurrentPlayerId => int.Parse(User.FindFirst("playerId")?.Value ?? "0");

    private void SetTokenCookie(string token)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = false,
            Expires = DateTime.UtcNow.AddHours(8),
            Path = "/"
        };
        Response.Cookies.Append(RealtimeAuthMiddleware.CookieName, token, cookieOptions);
    }

    private void ClearTokenCookie()
    {
        Response.Cookies.Delete(RealtimeAuthMiddleware.CookieName, new CookieOptions
        {
            HttpOnly = true,
            Path = "/"
        });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        await _authService.RegisterAsync(dto);
        return Ok(new { message = "Đăng ký tài khoản thành công" });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var (token, player) = await _authService.LoginAsync(dto);
        SetTokenCookie(token);

        var profile = await _authService.GetProfileAsync(player.PlayerId);
        return Ok(new
        {
            message = "Đăng nhập thành công",
            user = profile
        });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        var profile = await _authService.GetProfileAsync(CurrentPlayerId);
        return Ok(profile);
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        await _authService.ChangePasswordAsync(CurrentPlayerId, dto);
        ClearTokenCookie();
        return Ok(new { message = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại." });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        if (CurrentPlayerId > 0)
        {
            await _authService.LogoutAsync(CurrentPlayerId);
        }
        ClearTokenCookie();
        return Ok(new { message = "Đăng xuất thành công" });
    }
}
