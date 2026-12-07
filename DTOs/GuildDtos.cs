using System.ComponentModel.DataAnnotations;

namespace Game_backend_Thithu2.DTOs;

public class GuildListItemDto
{
    public int GuildId { get; set; }
    public string GuildName { get; set; } = null!;
    public string LeaderName { get; set; } = null!;
    public int CurrentMembers { get; set; }
    public int MaxMembers { get; set; }
    public int Treasury { get; set; }
}

public class CreateGuildDto
{
    [Required(ErrorMessage = "Tên bang không được để trống")]
    [MaxLength(50, ErrorMessage = "Tên bang tối đa 50 ký tự")]
    public string GuildName { get; set; } = null!;
}

public class UpdateGuildDto
{
    [Required(ErrorMessage = "Tên bang không được để trống")]
    [MaxLength(50, ErrorMessage = "Tên bang tối đa 50 ký tự")]
    public string GuildName { get; set; } = null!;

    [Range(10, 50, ErrorMessage = "Số thành viên tối đa phải từ 10 đến 50")]
    public int MaxMembers { get; set; }
}

public class GuildMemberDto
{
    public int PlayerId { get; set; }
    public string Username { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public string Rank { get; set; } = null!;
    public int ContributedGold { get; set; }
    public DateTime JoinedAt { get; set; }
}

public class JoinRequestDto
{
    public int RequestId { get; set; }
    public int PlayerId { get; set; }
    public string Username { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public int? GuildId { get; set; }
    public string? GuildName { get; set; }
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? HandledAt { get; set; }
}

public class ContributeGoldDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Số vàng góp phải lớn hơn 0")]
    public int Amount { get; set; }
}

public class SetRankDto
{
    [Required(ErrorMessage = "Chức danh không được để trống")]
    [RegularExpression("^(Officer|Member)$", ErrorMessage = "Chức danh chỉ có thể là Officer hoặc Member")]
    public string Rank { get; set; } = null!;
}

public class TransferLeadershipDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Mã người chơi không hợp lệ")]
    public int PlayerId { get; set; }
}
