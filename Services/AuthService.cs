using Game_backend_Thithu2.Data;
using Game_backend_Thithu2.DTOs;
using Game_backend_Thithu2.Middlewares;
using Game_backend_Thithu2.Models;
using Game_backend_Thithu2.Security;
using Microsoft.EntityFrameworkCore;

namespace Game_backend_Thithu2.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly JwtTokenService _jwt;

    public AuthService(AppDbContext db, JwtTokenService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task RegisterAsync(RegisterDto dto)
    {
        var username = dto.Username.Trim();
        var displayName = dto.DisplayName.Trim();

        if (displayName.Length == 0)
            throw AppException.BadRequest("Tên hiển thị không được để trống");

        if (await _db.Players.AnyAsync(p => p.Username == username))
            throw AppException.Conflict("Tên đăng nhập đã tồn tại");

        var player = new Player
        {
            Username = username,
            DisplayName = displayName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Gold = 1000,
            Role = "Player",
            IsLocked = false,
            TokenVersion = 0
        };

        _db.Players.Add(player);
        await _db.SaveChangesAsync();
    }

    public async Task<(string Token, Player Player)> LoginAsync(LoginDto dto)
    {
        var username = dto.Username.Trim();
        var player = await _db.Players.FirstOrDefaultAsync(p => p.Username == username);

        if (player == null || !BCrypt.Net.BCrypt.Verify(dto.Password, player.PasswordHash))
            throw AppException.Unauthorized("Tên đăng nhập hoặc mật khẩu không đúng");

        if (player.IsLocked)
            throw AppException.Unauthorized("Tài khoản đã bị khóa");

        return (_jwt.CreateToken(player), player);
    }

    public async Task<UserProfileDto> GetProfileAsync(int playerId)
    {
        var player = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.PlayerId == playerId)
            ?? throw AppException.NotFound("Không tìm thấy người chơi");

        var membership = await _db.GuildMembers.AsNoTracking()
            .Where(m => m.PlayerId == playerId)
            .Select(m => new { m.Rank, m.ContributedGold, GuildName = m.Guild.GuildName })
            .FirstOrDefaultAsync();

        return new UserProfileDto
        {
            PlayerId = player.PlayerId,
            Username = player.Username,
            DisplayName = player.DisplayName,
            Gold = player.Gold,
            Role = player.Role,
            GuildName = membership?.GuildName,
            Rank = membership?.Rank,
            ContributedGold = membership?.ContributedGold
        };
    }

    public async Task ChangePasswordAsync(int playerId, ChangePasswordDto dto)
    {
        var player = await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == playerId)
            ?? throw AppException.NotFound("Không tìm thấy người chơi");

        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, player.PasswordHash))
            throw AppException.BadRequest("Mật khẩu hiện tại không đúng");

        if (BCrypt.Net.BCrypt.Verify(dto.NewPassword, player.PasswordHash))
            throw AppException.BadRequest("Mật khẩu mới phải khác mật khẩu cũ");

        player.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        player.TokenVersion++; // thu hồi mọi token cũ ngay lập tức
        await _db.SaveChangesAsync();
    }

    public async Task LogoutAsync(int playerId)
    {
        var player = await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == playerId)
            ?? throw AppException.NotFound("Không tìm thấy người chơi");

        player.TokenVersion++; // thu hồi token hiện tại (và mọi phiên đang mở)
        await _db.SaveChangesAsync();
    }
}
