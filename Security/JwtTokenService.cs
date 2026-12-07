using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Game_backend_Thithu2.Models;
using Microsoft.IdentityModel.Tokens;

namespace Game_backend_Thithu2.Security;

public class JwtTokenService
{
    private readonly IConfiguration _config;

    public JwtTokenService(IConfiguration config)
    {
        _config = config;
    }

    public string CreateToken(Player player)
    {
        var key = _config["Jwt:Key"] ?? throw new InvalidOperationException("Thiếu cấu hình Jwt:Key");
        var issuer = _config["Jwt:Issuer"];
        var audience = _config["Jwt:Audience"];
        var expireMinutes = int.TryParse(_config["Jwt:ExpireMinutes"], out var m) ? m : 480;

        var claims = new List<Claim>
        {
            new("playerId", player.PlayerId.ToString()),
            new(JwtRegisteredClaimNames.Sub, player.PlayerId.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, player.Username),
            new("role", player.Role),
            new("tokenVersion", player.TokenVersion.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var creds = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expireMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public TokenValidationParameters BuildValidationParameters()
    {
        var key = _config["Jwt:Key"] ?? throw new InvalidOperationException("Thiếu cấu hình Jwt:Key");
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _config["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = _config["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    }

    public static ClaimsPrincipal? ValidateToken(string token, TokenValidationParameters parameters)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler();
            return handler.ValidateToken(token, parameters, out _);
        }
        catch
        {
            return null;
        }
    }
}
