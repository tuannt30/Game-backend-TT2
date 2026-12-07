using Game_backend_Thithu2.DTOs;
using Game_backend_Thithu2.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Game_backend_Thithu2.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly AdminService _adminService;

    public AdminController(AdminService adminService)
    {
        _adminService = adminService;
    }

    // Xem danh sách người chơi
    [HttpGet("players")]
    public async Task<IActionResult> GetPlayers([FromQuery] int page = 1, [FromQuery] int pageSize = 10, [FromQuery] string? search = null)
    {
        var result = await _adminService.GetPlayersAsync(page, pageSize, search);
        return Ok(result);
    }

    // Khóa / mở khóa tài khoản
    [HttpPut("players/{playerId:int}/lock")]
    public async Task<IActionResult> SetLock([FromRoute] int playerId, [FromBody] SetLockDto dto)
    {
        await _adminService.SetLockAsync(playerId, dto.IsLocked);
        var actionText = dto.IsLocked ? "Khóa" : "Mở khóa";
        return Ok(new { message = $"{actionText} tài khoản người chơi thành công" });
    }
}
