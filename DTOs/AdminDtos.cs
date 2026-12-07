using System.ComponentModel.DataAnnotations;

namespace Game_backend_Thithu2.DTOs;

public class AdminPlayerListItemDto
{
    public int PlayerId { get; set; }
    public string Username { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public int Gold { get; set; }
    public string Role { get; set; } = null!;
    public bool IsLocked { get; set; }
    public string? GuildName { get; set; }
}

public class SetLockDto
{
    public bool IsLocked { get; set; }
}
