using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EImza.Api.Data.Entities;
using Microsoft.IdentityModel.Tokens;

namespace EImza.Api.Services;

/// <summary>Admin kullanıcılar için JWT üretir.</summary>
public class TokenService(IConfiguration config)
{
    public string CreateAdminToken(User user)
    {
        var jwt = config.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username ?? string.Empty),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("must_change_pwd", user.MustChangePassword ? "true" : "false"),
        };

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(int.Parse(jwt["ExpireMinutes"] ?? "120")),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
