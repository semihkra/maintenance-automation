using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace MaintenanceAutomation.Infrastructure.Services;

public class JwtTokenGeneratorService : IJwtTokenGenerator
{
    private readonly IConfiguration _config;

    public JwtTokenGeneratorService(IConfiguration config) => _config = config;

    public (string Token, DateTime ExpiresAt) Generate(AppUser user)
    {
        var jwt = _config.GetSection("Jwt");
        var secret = jwt["Secret"] ?? "MaintenanceAutomationSuperSecretKey_CHANGEME_MIN32CHARS!";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("role", user.Role.ToString()),
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (user.OwnerUserId.HasValue)
        {
            claims.Add(new Claim("ownerUserId", user.OwnerUserId.Value.ToString()));
        }

        if (user.Expertise.HasValue)
        {
            claims.Add(new Claim("expertise", user.Expertise.Value.ToString()));
        }

        var expiry = jwt.GetValue<int>("ExpiryMinutes", 1440);
        var expiresAt = DateTime.UtcNow.AddMinutes(expiry);

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
