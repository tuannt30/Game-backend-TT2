using Game_backend_Thithu2.Models;
using Microsoft.EntityFrameworkCore;

namespace Game_backend_Thithu2.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Player> Players => Set<Player>();
    public DbSet<Guild> Guilds => Set<Guild>();
    public DbSet<GuildMember> GuildMembers => Set<GuildMember>();
    public DbSet<JoinRequest> JoinRequests => Set<JoinRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Player configuration
        modelBuilder.Entity<Player>(entity =>
        {
            entity.HasKey(e => e.PlayerId);
            entity.Property(e => e.Username).HasMaxLength(20).IsRequired();
            entity.HasIndex(e => e.Username).IsUnique();
            entity.Property(e => e.DisplayName).HasMaxLength(50).IsRequired();
            entity.Property(e => e.PasswordHash).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Role).HasMaxLength(10).HasDefaultValue("Player");
            entity.Property(e => e.IsLocked).HasDefaultValue(false);
            entity.Property(e => e.TokenVersion).HasDefaultValue(0);
        });

        // Guild configuration
        modelBuilder.Entity<Guild>(entity =>
        {
            entity.HasKey(e => e.GuildId);
            entity.Property(e => e.GuildName).HasMaxLength(50).IsRequired();
            entity.HasIndex(e => e.GuildName).IsUnique();
            entity.Property(e => e.MaxMembers).HasDefaultValue(10);
            entity.Property(e => e.Treasury).HasDefaultValue(0);
        });

        // GuildMember configuration
        modelBuilder.Entity<GuildMember>(entity =>
        {
            entity.HasKey(e => e.PlayerId);
            entity.Property(e => e.Rank).HasMaxLength(10).HasDefaultValue("Member");

            entity.HasOne(e => e.Player)
                .WithOne(p => p.Membership)
                .HasForeignKey<GuildMember>(e => e.PlayerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Guild)
                .WithMany(g => g.Members)
                .HasForeignKey(e => e.GuildId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // JoinRequest configuration
        modelBuilder.Entity<JoinRequest>(entity =>
        {
            entity.HasKey(e => e.RequestId);
            entity.Property(e => e.Status).HasMaxLength(10).HasDefaultValue("Pending");

            entity.HasOne(e => e.Player)
                .WithMany(p => p.JoinRequests)
                .HasForeignKey(e => e.PlayerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Guild)
                .WithMany(g => g.JoinRequests)
                .HasForeignKey(e => e.GuildId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);
        });
    }
}
