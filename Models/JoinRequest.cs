namespace Game_backend_Thithu2.Models;

public class JoinRequest
{
    public int RequestId { get; set; }
    public int PlayerId { get; set; }
    public int? GuildId { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? HandledAt { get; set; }

    public Player Player { get; set; } = null!;
    public Guild? Guild { get; set; }
}
