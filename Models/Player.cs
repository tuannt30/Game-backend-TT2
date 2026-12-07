namespace Game_backend_Thithu2.Models;

public class Player
{
    public int PlayerId { get; set; }
    public string Username { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public int Gold { get; set; }
    public string Role { get; set; } = "Player";
    public bool IsLocked { get; set; }
    public int TokenVersion { get; set; }

    public GuildMember? Membership { get; set; }
    public ICollection<JoinRequest> JoinRequests { get; set; } = new List<JoinRequest>();
}
