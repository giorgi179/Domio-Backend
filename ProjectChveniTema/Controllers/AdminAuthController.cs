using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProjectChveniTema.Dto.UserDro;
using ProjectChveniTema.Services.UserServices;

namespace ProjectChveniTema.Controllers;

[ApiController]
[Route("api/admin/auth")]
[AllowAnonymous]
public sealed class AdminAuthController(LoginServices loginServices) : ControllerBase
{
    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var result = await loginServices.AdminLoginAsync(
            dto,
            HttpContext.Connection.RemoteIpAddress?.ToString());

        if (!result.Success)
            return StatusCode(result.StatusCode, new { message = result.Message });

        return Ok(new { message = result.Message, data = result.Data });
    }
}
