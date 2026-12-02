
using Microsoft.AspNetCore.Mvc;
using ProjectChveniTema.Dto.UserDro;
using ProjectChveniTema.Localization;
using ProjectChveniTema.Services.UserServices;

namespace ProjectChveniTema.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UserController(RegisterServices registerServices) : ControllerBase
{
    // REGISTER
    [HttpPost("register-action")]
    public async Task<IActionResult> RegisterAction(RegisterUserDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = ApiTexts.Get("request.invalid") });

        var result = await registerServices.RegisterAsync(dto);

        if (!result.Success)
        {
            var response = new { message = result.Message };
            return result.Failure switch
            {
                RegisterFailure.EmailAlreadyExists => Conflict(response),
                RegisterFailure.EmailDeliveryFailed => StatusCode(StatusCodes.Status503ServiceUnavailable, response),
                _ => BadRequest(response)
            };
        }

        return Ok(new
        {
            message = result.Message
        });
    }

    // SEND VERIFICATION CODE AGAIN
    [HttpPost("register-verification")]
    public async Task<IActionResult> RegisterVerificationCode(ResendVerificationDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = ApiTexts.Get("request.invalid") });

        var result = await registerServices.RegisterVerificationCode(dto);

        if (!result.Success)
            return BadRequest(new
            {
                message = result.Message
            });

        return Ok(new
        {
            message = result.Message
        });
    }

    // VERIFY EMAIL
    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = ApiTexts.Get("request.invalid") });

        var result = await registerServices.VerifyEmailAsync(dto);

        if (!result.Success)
            return BadRequest(new
            {
                message = result.Message
            });

        return Ok(new
        {
            message = result.Message
        });
    }

}
