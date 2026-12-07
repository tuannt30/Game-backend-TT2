namespace Game_backend_Thithu2.Models;

public class Guild
{
    public int GuildId { get; set; }
    public string GuildName { get; set; } = null!;
    public int MaxMembers { get; set; } = 10;
    public int Treasury { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<GuildMember> Members { get; set; } = new List<GuildMember>();
    public ICollection<JoinRequest> JoinRequests { get; set; } = new List<JoinRequest>();
}
