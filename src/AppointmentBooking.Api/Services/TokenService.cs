using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AppointmentBooking.Api.Services;

public class JwtOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 60;
}

public class DemoUser
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "Staff";
}

public class DemoUsersOptions
{
    public List<DemoUser> Users { get; set; } = [];
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateToken(string username, string role);
}

public class TokenService(IOptions<JwtOptions> options, TimeProvider time) : ITokenService
{
    public (string Token, DateTime ExpiresAtUtc) CreateToken(string username, string role)
    {
        var o = options.Value;
        var now = time.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(o.ExpiryMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", username),
                new Claim("name", username),
                new Claim("role", role),
                new Claim("jti", Guid.NewGuid().ToString())
            ]),
            Issuer = o.Issuer,
            Audience = o.Audience,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.Key)),
                SecurityAlgorithms.HmacSha256)
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }
}
