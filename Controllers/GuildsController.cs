using Game_backend_Thithu2.DTOs;
using Game_backend_Thithu2.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Game_backend_Thithu2.Controllers;

[Authorize]
[ApiController]
[Route("api/guilds")]
public class GuildsController : ControllerBase
{
    private readonly GuildService _guildService;

    public GuildsController(GuildService guildService)
    {
        _guildService = guildService;
    }

    private int CurrentPlayerId => int.Parse(User.FindFirst("playerId")?.Value ?? "0");

    // Xem danh sách bang
    [HttpGet]
    public async Task<IActionResult> GetGuilds([FromQuery] int page = 1, [FromQuery] int pageSize = 10, [FromQuery] string? search = null)
    {
        var result = await _guildService.GetGuildsAsync(page, pageSize, search);
        return Ok(result);
    }

    // Tạo bang
    [HttpPost]
    public async Task<IActionResult> CreateGuild([FromBody] CreateGuildDto dto)
    {
        var guild = await _guildService.CreateGuildAsync(CurrentPlayerId, dto);
        return CreatedAtAction(nameof(GetGuilds), new { id = guild.GuildId }, new { message = "Tạo bang hội thành công", guildId = guild.GuildId, guildName = guild.GuildName });
    }

    // Gửi đơn xin gia nhập bang
    [HttpPost("{guildId:int}/join-requests")]
    public async Task<IActionResult> SendJoinRequest([FromRoute] int guildId)
    {
        var req = await _guildService.SendJoinRequestAsync(CurrentPlayerId, guildId);
        return Ok(new { message = "Gửi đơn xin gia nhập thành công", requestId = req.RequestId });
    }

    // Xem các đơn của mình
    [HttpGet("my-requests")]
    public async Task<IActionResult> GetMyRequests()
    {
        var requests = await _guildService.GetMyRequestsAsync(CurrentPlayerId);
        return Ok(requests);
    }

    // Hủy đơn đang Pending
    [HttpDelete("my-requests/{requestId:int}")]
    public async Task<IActionResult> CancelRequest([FromRoute] int requestId)
    {
        await _guildService.CancelRequestAsync(CurrentPlayerId, requestId);
        return Ok(new { message = "Hủy đơn xin gia nhập thành công" });
    }

    // Xem danh sách thành viên bang mình
    [HttpGet("my-guild/members")]
    public async Task<IActionResult> GetMyGuildMembers()
    {
        var members = await _guildService.GetMyGuildMembersAsync(CurrentPlayerId);
        return Ok(members);
    }

    // Góp vàng vào quỹ bang
    [HttpPost("my-guild/contribute")]
    public async Task<IActionResult> ContributeGold([FromBody] ContributeGoldDto dto)
    {
        await _guildService.ContributeGoldAsync(CurrentPlayerId, dto);
        return Ok(new { message = "Góp vàng thành công" });
    }

    // Rời bang
    [HttpPost("my-guild/leave")]
    public async Task<IActionResult> LeaveGuild()
    {
        await _guildService.LeaveGuildAsync(CurrentPlayerId);
        return Ok(new { message = "Rời bang hội thành công" });
    }

    // (Officer/Leader) Xem danh sách đơn Pending
    [HttpGet("my-guild/requests")]
    public async Task<IActionResult> GetGuildPendingRequests()
    {
        var requests = await _guildService.GetGuildPendingRequestsAsync(CurrentPlayerId);
        return Ok(requests);
    }

    // (Officer/Leader) Duyệt đơn
    [HttpPost("my-guild/requests/{requestId:int}/accept")]
    public async Task<IActionResult> AcceptRequest([FromRoute] int requestId)
    {
        await _guildService.AcceptRequestAsync(CurrentPlayerId, requestId);
        return Ok(new { message = "Duyệt đơn gia nhập thành công" });
    }

    // (Officer/Leader) Từ chối đơn
    [HttpPost("my-guild/requests/{requestId:int}/reject")]
    public async Task<IActionResult> RejectRequest([FromRoute] int requestId)
    {
        await _guildService.RejectRequestAsync(CurrentPlayerId, requestId);
        return Ok(new { message = "Từ chối đơn gia nhập thành công" });
    }

    // (Officer/Leader) Đuổi thành viên
    [HttpDelete("my-guild/members/{targetPlayerId:int}")]
    public async Task<IActionResult> KickMember([FromRoute] int targetPlayerId)
    {
        await _guildService.KickMemberAsync(CurrentPlayerId, targetPlayerId);
        return Ok(new { message = "Đuổi thành viên khỏi bang hội thành công" });
    }

    // (Leader) Cập nhật bang
    [HttpPut("my-guild")]
    public async Task<IActionResult> UpdateGuild([FromBody] UpdateGuildDto dto)
    {
        await _guildService.UpdateGuildAsync(CurrentPlayerId, dto);
        return Ok(new { message = "Cập nhật thông tin bang hội thành công" });
    }

    // (Leader) Thăng / giáng chức
    [HttpPut("my-guild/members/{targetPlayerId:int}/rank")]
    public async Task<IActionResult> SetRank([FromRoute] int targetPlayerId, [FromBody] SetRankDto dto)
    {
        await _guildService.SetRankAsync(CurrentPlayerId, targetPlayerId, dto);
        return Ok(new { message = "Cập nhật chức danh thành công" });
    }

    // (Leader) Nhường chức Leader
    [HttpPost("my-guild/transfer-leadership")]
    public async Task<IActionResult> TransferLeadership([FromBody] TransferLeadershipDto dto)
    {
        await _guildService.TransferLeadershipAsync(CurrentPlayerId, dto);
        return Ok(new { message = "Nhường chức bang chủ thành công" });
    }

    // (Leader) Giải tán bang
    [HttpDelete("my-guild")]
    public async Task<IActionResult> DisbandGuild()
    {
        await _guildService.DisbandGuildAsync(CurrentPlayerId);
        return Ok(new { message = "Giải tán bang hội thành công" });
    }
}
