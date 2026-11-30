using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProjectChveniTema.Dto.UserDro;
using ProjectChveniTema.Localization;
using ProjectChveniTema.Services.UserServices;

namespace ProjectChveniTema.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController(LoginServices loginServices) : ControllerBase
{
    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    private IActionResult ToResponse(AuthResult r) =>
        r.Success
            ? Ok(new { message = r.Message, data = r.Data })
            : StatusCode(r.StatusCode, new { message = r.Message });

    // ემაილი/ტელეფონი არსებობს თუ არა
    [HttpPost("check-identifier")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> CheckIdentifier(CheckIdentifierDto dto)
    {
        var (exists, type, valid) = await loginServices.ExistsAsync(dto.Identifier);
        if (!valid) return BadRequest(new { message = ApiTexts.Get("auth.invalidPhone") });

        return Ok(new { exists, type });
    }

    // LOGIN (ემაილი ან ტელეფონი + პაროლი)
    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginDto dto)
        => ToResponse(await loginServices.LoginAsync(dto, ClientIp));

    [HttpPost("google")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Google(GoogleLoginDto dto)
        => ToResponse(await loginServices.GoogleLoginAsync(dto, ClientIp));

    [HttpPost("facebook")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Facebook(FacebookLoginDto dto)
        => ToResponse(await loginServices.FacebookLoginAsync(dto, ClientIp));

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshTokenDto dto)
        => ToResponse(await loginServices.RefreshAsync(dto, ClientIp));

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshTokenDto dto)
        => ToResponse(await loginServices.LogoutAsync(dto));

    // დაცული endpoint-ის მაგალითი
    [Authorize]
    [HttpGet("me")]
    public IActionResult Me() => Ok(new
    {
        id = User.FindFirstValue(ClaimTypes.NameIdentifier),
        email = User.FindFirstValue(ClaimTypes.Email),
        name = User.FindFirstValue(ClaimTypes.Name),
        role = User.FindFirstValue(ClaimTypes.Role)
    });
}