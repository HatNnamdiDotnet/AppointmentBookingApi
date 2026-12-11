using System.Security.Cryptography;
using System.Text;
using AppointmentBooking.Api.Dtos;
using AppointmentBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AppointmentBooking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController(IOptions<DemoUsersOptions> demoUsers, ITokenService tokens) : ControllerBase
{
    /// <summary>Sign in with a demo account and receive a JWT.</summary>
    /// <remarks>
    /// Demo accounts live in appsettings.Development.json: admin and staff.
    /// A real system would use a proper identity provider such as Azure AD.
    /// </remarks>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public ActionResult<LoginResponse> Login(LoginRequest request)
    {
        var user = demoUsers.Value.Users.FirstOrDefault(u =>
            u.Username.Equals(request.Username, StringComparison.OrdinalIgnoreCase));

        var valid = user is not null && FixedTimeEquals(user.Password, request.Password);
        if (!valid)
            return Unauthorized(new ProblemDetails { Status = 401, Title = "Invalid username or password." });

        var (token, expires) = tokens.CreateToken(user!.Username, user.Role);
        return Ok(new LoginResponse(token, expires));
    }

    private static bool FixedTimeEquals(string a, string b)
        => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
