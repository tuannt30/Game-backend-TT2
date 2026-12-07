using Game_backend_Thithu2.Data;
using Game_backend_Thithu2.DTOs;
using Game_backend_Thithu2.Middlewares;
using Game_backend_Thithu2.Models;
using Microsoft.EntityFrameworkCore;

namespace Game_backend_Thithu2.Services;

public class GuildService
{
    private readonly AppDbContext _db;

    public GuildService(AppDbContext db)
    {
        _db = db;
    }

    // Helper: lấy membership hiện tại của người chơi (null nếu chưa có bang)
    private async Task<GuildMember?> GetMyMembershipAsync(int playerId)
        => await _db.GuildMembers.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == playerId);

    private async Task<Player?> GetPlayerAsync(int playerId)
        => await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == playerId);

    // Đảm bảo người chơi là Player (không phải Admin)
    private void EnsureNotAdmin(string role)
    {
        if (role == "Admin")
            throw AppException.Forbidden("Admin không được tham gia bang hội");
    }

    // ---------- Danh sách bang (public, mọi người chơi đăng nhập đều xem được) ----------
    public async Task<PagedResultDto<GuildListItemDto>> GetGuildsAsync(int page, int pageSize, string? search)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 20) pageSize = 20;

        var query = _db.Guilds.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(g => g.GuildName.Contains(search));

        var totalItems = await query.CountAsync();
        var totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

        var items = await query
            .OrderBy(g => g.GuildName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(g => new GuildListItemDto
            {
                GuildId = g.GuildId,
                GuildName = g.GuildName,
                LeaderName = g.Members.Where(m => m.Rank == "Leader")
                    .Select(m => m.Player.DisplayName)
                    .FirstOrDefault() ?? "",
                CurrentMembers = g.Members.Count,
                MaxMembers = g.MaxMembers,
                Treasury = g.Treasury
            })
            .ToListAsync();

        return new PagedResultDto<GuildListItemDto>
        {
            Items = items,
            TotalItems = totalItems,
            TotalPages = totalPages,
            Page = page,
            PageSize = pageSize
        };
    }

    // ---------- Tạo bang ----------
    public async Task<Guild> CreateGuildAsync(int playerId, CreateGuildDto dto)
    {
        var player = await GetPlayerAsync(playerId) ?? throw AppException.NotFound("Không tìm thấy người chơi");
        EnsureNotAdmin(player.Role);

        if (player.Gold < 500)
            throw AppException.BadRequest("Không đủ Gold để tạo bang (cần 500 Gold)");

        if (await GetMyMembershipAsync(playerId) != null)
            throw AppException.BadRequest("Bạn đã có bang hội, không thể tạo bang mới");

        var guildName = dto.GuildName.Trim();
        if (await _db.Guilds.AnyAsync(g => g.GuildName == guildName))
            throw AppException.Conflict("Tên bang đã tồn tại");

        await using var tx = await _db.Database.BeginTransactionAsync();

        try
        {
            player.Gold -= 500;

            var guild = new Guild
            {
                GuildName = guildName,
                MaxMembers = 10,
                Treasury = 0,
                CreatedAt = DateTime.UtcNow
            };

            _db.Guilds.Add(guild);
            await _db.SaveChangesAsync();

            _db.GuildMembers.Add(new GuildMember
            {
                PlayerId = playerId,
                GuildId = guild.GuildId,
                Rank = "Leader",
                ContributedGold = 0,
                JoinedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return guild;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // ---------- Gửi đơn xin gia nhập ----------
    public async Task<JoinRequest> SendJoinRequestAsync(int playerId, int guildId)
    {
        var player = await GetPlayerAsync(playerId) ?? throw AppException.NotFound("Không tìm thấy người chơi");
        EnsureNotAdmin(player.Role);

        if (await GetMyMembershipAsync(playerId) != null)
            throw AppException.BadRequest("Bạn đã có bang hội, không thể gửi đơn");

        var guild = await _db.Guilds.AsNoTracking().FirstOrDefaultAsync(g => g.GuildId == guildId)
            ?? throw AppException.NotFound("Không tìm thấy bang hội");

        var currentMembers = await _db.GuildMembers.CountAsync(m => m.GuildId == guildId);
        if (currentMembers >= guild.MaxMembers)
            throw AppException.BadRequest("Bang hội đã đủ số lượng thành viên");

        if (await _db.JoinRequests.AnyAsync(r => r.PlayerId == playerId && r.Status == "Pending"))
            throw AppException.BadRequest("Bạn đang có một đơn xin gia nhập đang chờ duyệt");

        var request = new JoinRequest
        {
            PlayerId = playerId,
            GuildId = guildId,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        _db.JoinRequests.Add(request);
        await _db.SaveChangesAsync();

        return request;
    }

        // ---------- Xem đơn của mình ----------
        public async Task<List<JoinRequestDto>> GetMyRequestsAsync(int playerId)
        {
            return await _db.JoinRequests.AsNoTracking()
                .Where(r => r.PlayerId == playerId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new JoinRequestDto
                {
                    RequestId = r.RequestId,
                    PlayerId = r.PlayerId,
                    Username = r.Player.Username,
                    DisplayName = r.Player.DisplayName,
                    GuildId = r.GuildId,
                    GuildName = r.Guild != null ? r.Guild.GuildName : null,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt,
                    HandledAt = r.HandledAt
                })
                .ToListAsync();
        }

    // ---------- Hủy đơn ----------
    public async Task CancelRequestAsync(int playerId, int requestId)
    {
        var request = await _db.JoinRequests.FirstOrDefaultAsync(r => r.RequestId == requestId && r.PlayerId == playerId)
            ?? throw AppException.NotFound("Không tìm thấy đơn xin gia nhập");

        if (request.Status != "Pending")
            throw AppException.BadRequest("Chỉ có thể hủy đơn đang ở trạng thái Pending");

        request.Status = "Cancelled";
        await _db.SaveChangesAsync();
    }

    // ---------- Thành viên bang của tôi ----------
    public async Task<List<GuildMemberDto>> GetMyGuildMembersAsync(int playerId)
    {
        var myMember = await GetMyMembershipAsync(playerId)
            ?? throw AppException.Forbidden("Bạn chưa tham gia bang hội nào");

        var members = await _db.GuildMembers.AsNoTracking()
            .Where(m => m.GuildId == myMember.GuildId)
            .Select(m => new GuildMemberDto
            {
                PlayerId = m.PlayerId,
                Username = m.Player.Username,
                DisplayName = m.Player.DisplayName,
                Rank = m.Rank,
                ContributedGold = m.ContributedGold,
                JoinedAt = m.JoinedAt
            })
            .ToListAsync();

        var rankOrder = new Dictionary<string, int> { { "Leader", 0 }, { "Officer", 1 }, { "Member", 2 } };

        return members
            .OrderBy(m => rankOrder.GetValueOrDefault(m.Rank, 3))
            .ThenByDescending(m => m.ContributedGold)
            .ToList();
    }

    // ---------- Góp vàng ----------
    public async Task ContributeGoldAsync(int playerId, ContributeGoldDto dto)
    {
        if (dto.Amount <= 0)
            throw AppException.BadRequest("Số vàng góp phải lớn hơn 0");

        var player = await GetPlayerAsync(playerId) ?? throw AppException.NotFound("Không tìm thấy người chơi");
        var myMember = await _db.GuildMembers.FirstOrDefaultAsync(m => m.PlayerId == playerId)
            ?? throw AppException.Forbidden("Bạn chưa tham gia bang hội nào");

        if (player.Gold < dto.Amount)
            throw AppException.BadRequest("Bạn không đủ Gold để góp");

        await using var tx = await _db.Database.BeginTransactionAsync();

        try
        {
            player.Gold -= dto.Amount;
            myMember.ContributedGold += dto.Amount;

            var guild = await _db.Guilds.FirstOrDefaultAsync(g => g.GuildId == myMember.GuildId)
                ?? throw AppException.NotFound("Không tìm thấy bang hội");
            guild.Treasury += dto.Amount;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // ---------- Rời bang ----------
    public async Task LeaveGuildAsync(int playerId)
    {
        var player = await GetPlayerAsync(playerId) ?? throw AppException.NotFound("Không tìm thấy người chơi");
        var myMember = await _db.GuildMembers.FirstOrDefaultAsync(m => m.PlayerId == playerId)
            ?? throw AppException.Forbidden("Bạn chưa tham gia bang hội nào");

        if (myMember.Rank == "Leader")
        {
            var memberCount = await _db.GuildMembers.CountAsync(m => m.GuildId == myMember.GuildId);
            if (memberCount > 1)
                throw AppException.BadRequest("Leader không thể rời bang khi còn thành viên khác. Hãy giải tán bang hoặc nhường chức.");
        }

        _db.GuildMembers.Remove(myMember);
        await _db.SaveChangesAsync();
    }

    // ---------- Danh sách đơn Pending của bang mình (Officer/Leader) ----------
    public async Task<List<JoinRequestDto>> GetGuildPendingRequestsAsync(int playerId)
    {
        var myMember = await GetMyMembershipAsync(playerId)
            ?? throw AppException.Forbidden("Bạn chưa tham gia bang hội nào");

        if (myMember.Rank != "Leader" && myMember.Rank != "Officer")
            throw AppException.Forbidden("Chỉ Leader hoặc Officer mới xem được danh sách đơn");

        return await _db.JoinRequests.AsNoTracking()
            .Where(r => r.GuildId == myMember.GuildId && r.Status == "Pending")
            .OrderBy(r => r.CreatedAt)
            .Select(r => new JoinRequestDto
            {
                RequestId = r.RequestId,
                PlayerId = r.PlayerId,
                Username = r.Player.Username,
                DisplayName = r.Player.DisplayName,
                GuildId = r.GuildId,
                GuildName = r.Guild != null ? r.Guild.GuildName : null,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                HandledAt = r.HandledAt
            })
            .ToListAsync();
    }

    // ---------- Duyệt đơn ----------
    public async Task AcceptRequestAsync(int playerId, int requestId)
    {
        var myMember = await GetMyMembershipAsync(playerId)
            ?? throw AppException.Forbidden("Bạn chưa tham gia bang hội nào");

        if (myMember.Rank != "Leader" && myMember.Rank != "Officer")
            throw AppException.Forbidden("Chỉ Leader hoặc Officer mới duyệt đơn");

        var request = await _db.JoinRequests
            .Include(r => r.Player)
            .Include(r => r.Guild)
            .FirstOrDefaultAsync(r => r.RequestId == requestId && r.GuildId == myMember.GuildId)
            ?? throw AppException.NotFound("Không tìm thấy đơn xin gia nhập");

        if (request.Status != "Pending")
            throw AppException.BadRequest("Chỉ có thể duyệt đơn ở trạng thái Pending");

        var guild = await _db.Guilds.FirstOrDefaultAsync(g => g.GuildId == myMember.GuildId)
            ?? throw AppException.NotFound("Không tìm thấy bang hội");

        var currentMembers = await _db.GuildMembers.CountAsync(m => m.GuildId == guild.GuildId);
        if (currentMembers >= guild.MaxMembers)
            throw AppException.BadRequest("Bang hội đã đủ thành viên, không thể duyệt đơn này");

        if (await _db.GuildMembers.AnyAsync(m => m.PlayerId == request.PlayerId))
            throw AppException.BadRequest("Người gửi đơn đã tham gia bang hội khác, không thể duyệt");

        await using var tx = await _db.Database.BeginTransactionAsync();

        try
        {
            request.Status = "Accepted";
            request.HandledAt = DateTime.UtcNow;

            _db.GuildMembers.Add(new GuildMember
            {
                PlayerId = request.PlayerId,
                GuildId = guild.GuildId,
                Rank = "Member",
                ContributedGold = 0,
                JoinedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // ---------- Từ chối đơn ----------
    public async Task RejectRequestAsync(int playerId, int requestId)
    {
        var myMember = await GetMyMembershipAsync(playerId)
            ?? throw AppException.Forbidden("Bạn chưa tham gia bang hội nào");

        if (myMember.Rank != "Leader" && myMember.Rank != "Officer")
            throw AppException.Forbidden("Chỉ Leader hoặc Officer mới từ chối đơn");

        var request = await _db.JoinRequests.FirstOrDefaultAsync(r => r.RequestId == requestId && r.GuildId == myMember.GuildId)
            ?? throw AppException.NotFound("Không tìm thấy đơn xin gia nhập");

        if (request.Status != "Pending")
            throw AppException.BadRequest("Chỉ có thể từ chối đơn ở trạng thái Pending");

        request.Status = "Rejected";
        request.HandledAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    // ---------- Đuổi thành viên ----------
    public async Task KickMemberAsync(int playerId, int targetPlayerId)
    {
        var myMember = await GetMyMembershipAsync(playerId)
            ?? throw AppException.Forbidden("Bạn chưa tham gia bang hội nào");

        if (myMember.Rank != "Leader" && myMember.Rank != "Officer")
            throw AppException.Forbidden("Chỉ Leader hoặc Officer mới đuổi thành viên");

        if (playerId == targetPlayerId)
            throw AppException.BadRequest("Không thể tự đuổi chính mình");

        var targetMember = await _db.GuildMembers.FirstOrDefaultAsync(m => m.PlayerId == targetPlayerId && m.GuildId == myMember.GuildId)
            ?? throw AppException.NotFound("Thành viên không tồn tại trong bang này");

        // Officer chỉ đuổi được Member; Leader đuổi được Officer và Member
        if (myMember.Rank == "Officer" && targetMember.Rank != "Member")
            throw AppException.Forbidden("Officer chỉ được đuổi thành viên có Rank là Member");

        if (targetMember.Rank == "Leader")
            throw AppException.Forbidden("Không thể đuổi Leader");

        _db.GuildMembers.Remove(targetMember);
        await _db.SaveChangesAsync();
    }

    // ---------- Cập nhật bang (Leader) ----------
    public async Task UpdateGuildAsync(int playerId, UpdateGuildDto dto)
    {
        var myMember = await GetMyMembershipAsync(playerId)
            ?? throw AppException.Forbidden("Bạn chưa tham gia bang hội nào");

        if (myMember.Rank != "Leader")
            throw AppException.Forbidden("Chỉ Leader mới cập nhật thông tin bang");

        var guild = await _db.Guilds.FirstOrDefaultAsync(g => g.GuildId == myMember.GuildId)
            ?? throw AppException.NotFound("Không tìm thấy bang hội");

        var newName = dto.GuildName.Trim();
        if (newName != guild.GuildName && await _db.Guilds.AnyAsync(g => g.GuildName == newName))
            throw AppException.Conflict("Tên bang đã tồn tại");

        if (dto.MaxMembers < 10 || dto.MaxMembers > 50)
            throw AppException.BadRequest("Số thành viên tối đa phải từ 10 đến 50");

        var currentMembers = await _db.GuildMembers.CountAsync(m => m.GuildId == guild.GuildId);
        if (dto.MaxMembers < currentMembers)
            throw AppException.BadRequest("Số thành viên tối đa không được nhỏ hơn số thành viên hiện tại");

        guild.GuildName = newName;
        guild.MaxMembers = dto.MaxMembers;
        await _db.SaveChangesAsync();
    }

    // ---------- Thăng/giáng chức (Leader) ----------
    public async Task SetRankAsync(int playerId, int targetPlayerId, SetRankDto dto)
    {
        var myMember = await GetMyMembershipAsync(playerId)
            ?? throw AppException.Forbidden("Bạn chưa tham gia bang hội nào");

        if (myMember.Rank != "Leader")
            throw AppException.Forbidden("Chỉ Leader mới thăng/giáng chức");

        if (playerId == targetPlayerId)
            throw AppException.BadRequest("Không thể thăng/giáng chức cho chính mình");

        var targetMember = await _db.GuildMembers.FirstOrDefaultAsync(m => m.PlayerId == targetPlayerId && m.GuildId == myMember.GuildId)
            ?? throw AppException.NotFound("Thành viên không tồn tại trong bang này");

        var newRank = dto.Rank;
        if (newRank != "Officer" && newRank != "Member")
            throw AppException.BadRequest("Chức danh chỉ có thể là Officer hoặc Member");

        if (targetMember.Rank == newRank)
            throw AppException.BadRequest("Thành viên đã có chức danh này");

        if (newRank == "Officer")
        {
            var officerCount = await _db.GuildMembers.CountAsync(m => m.GuildId == myMember.GuildId && m.Rank == "Officer");
            if (officerCount >= 3)
                throw AppException.BadRequest("Bang hội đã đạt tối đa 3 Officer");
        }

        targetMember.Rank = newRank;
        await _db.SaveChangesAsync();
    }

    // ---------- Nhường chức Leader (Leader) ----------
    public async Task TransferLeadershipAsync(int playerId, TransferLeadershipDto dto)
    {
        var myMember = await _db.GuildMembers.FirstOrDefaultAsync(m => m.PlayerId == playerId)
            ?? throw AppException.Forbidden("Bạn chưa tham gia bang hội nào");

        if (myMember.Rank != "Leader")
            throw AppException.Forbidden("Chỉ Leader mới nhường chức");

        if (playerId == dto.PlayerId)
            throw AppException.BadRequest("Không thể nhường chức cho chính mình");

        var targetMember = await _db.GuildMembers.FirstOrDefaultAsync(m => m.PlayerId == dto.PlayerId && m.GuildId == myMember.GuildId)
            ?? throw AppException.NotFound("Thành viên không tồn tại trong bang này");

        await using var tx = await _db.Database.BeginTransactionAsync();

        try
        {
            myMember.Rank = "Member";
            targetMember.Rank = "Leader";

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // ---------- Giải tán bang (Leader) ----------
    public async Task DisbandGuildAsync(int playerId)
    {
        var myMember = await GetMyMembershipAsync(playerId)
            ?? throw AppException.Forbidden("Bạn chưa tham gia bang hội nào");

        if (myMember.Rank != "Leader")
            throw AppException.Forbidden("Chỉ Leader mới giải tán bang");

        var guild = await _db.Guilds
            .Include(g => g.Members)
            .Include(g => g.JoinRequests)
            .FirstOrDefaultAsync(g => g.GuildId == myMember.GuildId)
            ?? throw AppException.NotFound("Không tìm thấy bang hội");

        if (guild.Members.Count > 1)
            throw AppException.BadRequest("Chỉ có thể giải tán bang khi chỉ còn Leader");

        var player = await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == playerId)
            ?? throw AppException.NotFound("Không tìm thấy người chơi");

        await using var tx = await _db.Database.BeginTransactionAsync();

        try
        {
            // Hoàn Treasury về Gold của Leader
            player.Gold += guild.Treasury;
            guild.Treasury = 0;

            // Các đơn Pending chuyển Rejected
            foreach (var req in guild.JoinRequests.Where(r => r.Status == "Pending"))
            {
                req.Status = "Rejected";
                req.HandledAt = DateTime.UtcNow;
            }

            // Xóa bang (cascade xóa Members & JoinRequests)
            _db.Guilds.Remove(guild);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
