using Game_backend_Thithu2.Data;
using Game_backend_Thithu2.DTOs;
using Game_backend_Thithu2.Middlewares;
using Game_backend_Thithu2.Models;
using Microsoft.EntityFrameworkCore;

namespace Game_backend_Thithu2.Services;

public class AdminService
{
    private readonly AppDbContext _db;

    public AdminService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResultDto<AdminPlayerListItemDto>> GetPlayersAsync(int page, int pageSize, string? search)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 20) pageSize = 20;

        var query = _db.Players.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Username.Contains(search));

        var totalItems = await query.CountAsync();
        var totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

        var items = await query
            .OrderBy(p => p.PlayerId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new AdminPlayerListItemDto
            {
                PlayerId = p.PlayerId,
                Username = p.Username,
                DisplayName = p.DisplayName,
                Gold = p.Gold,
                Role = p.Role,
                IsLocked = p.IsLocked,
                GuildName = p.Membership != null ? p.Membership.Guild.GuildName : null
            })
            .ToListAsync();

        return new PagedResultDto<AdminPlayerListItemDto>
        {
            Items = items,
            TotalItems = totalItems,
            TotalPages = totalPages,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task SetLockAsync(int playerId, bool isLocked)
    {
        var player = await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == playerId)
            ?? throw AppException.NotFound("Không tìm thấy người chơi");

        if (player.Role == "Admin")
            throw AppException.BadRequest("Không thể khóa tài khoản Admin");

        player.IsLocked = isLocked;
        // optional: increment TokenVersion to kick immediately? Spec: "người bị khóa không gọi được API nào nữa, kể cả khi đang đăng nhập"
        // middleware checks IsLocked on every request → blocked immediately. TokenVersion not needed.
        await _db.SaveChangesAsync();
    }
}
