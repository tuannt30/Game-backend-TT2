using Game_backend_Thithu2.Models;
using Microsoft.EntityFrameworkCore;

namespace Game_backend_Thithu2.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext context)
    {
        await context.Database.MigrateAsync();

        if (await context.Players.AnyAsync())
            return; // Idempotent check

        var defaultPasswordHash = BCrypt.Net.BCrypt.HashPassword("Abc@123");
        var now = DateTime.UtcNow;

        // 1 Admin + 10 Players
        var admin = new Player
        {
            Username = "admin",
            DisplayName = "Administrator",
            PasswordHash = defaultPasswordHash,
            Gold = 1000,
            Role = "Admin",
            IsLocked = false,
            TokenVersion = 0
        };

        var players = new List<Player>();
        for (int i = 1; i <= 10; i++)
        {
            players.Add(new Player
            {
                Username = $"player{i}",
                DisplayName = $"Người chơi {i}",
                PasswordHash = defaultPasswordHash,
                Gold = 1000,
                Role = "Player",
                IsLocked = false,
                TokenVersion = 0
            });
        }

        context.Players.Add(admin);
        context.Players.AddRange(players);
        await context.SaveChangesAsync();

        // 2 Guilds
        var guild1 = new Guild
        {
            GuildName = "DragonSlayers",
            MaxMembers = 10,
            Treasury = 1500,
            CreatedAt = now.AddDays(-10)
        };

        var guild2 = new Guild
        {
            GuildName = "ShadowGuild",
            MaxMembers = 10,
            Treasury = 800,
            CreatedAt = now.AddDays(-5)
        };

        context.Guilds.AddRange(guild1, guild2);
        await context.SaveChangesAsync();

        // Guild 1 Members (Leader: p1, Officer: p2, Member: p3, p4)
        var members1 = new List<GuildMember>
        {
            new GuildMember { PlayerId = players[0].PlayerId, GuildId = guild1.GuildId, Rank = "Leader", ContributedGold = 500, JoinedAt = now.AddDays(-10) },
            new GuildMember { PlayerId = players[1].PlayerId, GuildId = guild1.GuildId, Rank = "Officer", ContributedGold = 300, JoinedAt = now.AddDays(-9) },
            new GuildMember { PlayerId = players[2].PlayerId, GuildId = guild1.GuildId, Rank = "Member", ContributedGold = 200, JoinedAt = now.AddDays(-8) },
            new GuildMember { PlayerId = players[3].PlayerId, GuildId = guild1.GuildId, Rank = "Member", ContributedGold = 100, JoinedAt = now.AddDays(-7) }
        };

        // Guild 2 Members (Leader: p5, Officer: p6, Member: p7)
        var members2 = new List<GuildMember>
        {
            new GuildMember { PlayerId = players[4].PlayerId, GuildId = guild2.GuildId, Rank = "Leader", ContributedGold = 400, JoinedAt = now.AddDays(-5) },
            new GuildMember { PlayerId = players[5].PlayerId, GuildId = guild2.GuildId, Rank = "Officer", ContributedGold = 250, JoinedAt = now.AddDays(-4) },
            new GuildMember { PlayerId = players[6].PlayerId, GuildId = guild2.GuildId, Rank = "Member", ContributedGold = 150, JoinedAt = now.AddDays(-3) }
        };

        context.GuildMembers.AddRange(members1);
        context.GuildMembers.AddRange(members2);
        await context.SaveChangesAsync();

        // Players p8, p9, p10 remain without guild (3 players)

        // 3 JoinRequests (Pending, Accepted, Rejected)
        var requests = new List<JoinRequest>
        {
            new JoinRequest { PlayerId = players[2].PlayerId, GuildId = guild1.GuildId, Status = "Accepted", CreatedAt = now.AddDays(-9), HandledAt = now.AddDays(-8) },
            new JoinRequest { PlayerId = players[7].PlayerId, GuildId = guild1.GuildId, Status = "Pending", CreatedAt = now.AddDays(-1), HandledAt = null },
            new JoinRequest { PlayerId = players[7].PlayerId, GuildId = guild2.GuildId, Status = "Rejected", CreatedAt = now.AddDays(-3), HandledAt = now.AddDays(-2) }
        };

        context.JoinRequests.AddRange(requests);
        await context.SaveChangesAsync();
    }
}
