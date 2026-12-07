using System.ComponentModel.DataAnnotations;

namespace Game_backend_Thithu2.DTOs;

public class RegisterDto
{
    [Required(ErrorMessage = "Tên đăng nhập không được để trống")]
    [RegularExpression(@"^[a-zA-Z0-9]{4,20}$", ErrorMessage = "Tên đăng nhập phải từ 4-20 ký tự và chỉ chứa chữ cái không dấu hoặc chữ số")]
    public string Username { get; set; } = null!;

    [Required(ErrorMessage = "Mật khẩu không được để trống")]
    [MinLength(6, ErrorMessage = "Mật khẩu phải có tối thiểu 6 ký tự")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "Tên hiển thị không được để trống")]
    [MaxLength(50, ErrorMessage = "Tên hiển thị tối đa 50 ký tự")]
    public string DisplayName { get; set; } = null!;
}

public class LoginDto
{
    [Required(ErrorMessage = "Tên đăng nhập không được để trống")]
    public string Username { get; set; } = null!;

    [Required(ErrorMessage = "Mật khẩu không được để trống")]
    public string Password { get; set; } = null!;
}

public class UserProfileDto
{
    public int PlayerId { get; set; }
    public string Username { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public int Gold { get; set; }
    public string Role { get; set; } = null!;
    public string? GuildName { get; set; }
    public string? Rank { get; set; }
    public int? ContributedGold { get; set; }
}

public class ChangePasswordDto
{
    [Required(ErrorMessage = "Mật khẩu hiện tại không được để trống")]
    public string CurrentPassword { get; set; } = null!;

    [Required(ErrorMessage = "Mật khẩu mới không được để trống")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có tối thiểu 6 ký tự")]
    public string NewPassword { get; set; } = null!;
}
