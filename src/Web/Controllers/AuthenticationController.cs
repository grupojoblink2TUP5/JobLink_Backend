using Application.DTOs.Authentication.Request;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

[ApiController]
[Route("api/authentication")]
public class AuthenticationController : ControllerBase
{
    private readonly ICustomAuthenticationService _service;

    public AuthenticationController(
        ICustomAuthenticationService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Authenticate(
        [FromBody] AuthenticationRequest request)
    {
        var token =
            await _service.AuthenticateAsync(request);

        return Ok(token);
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request)
    {
        await _service.ForgotPasswordAsync(request);

        return Ok(new
        {
            message = "Si el correo está registrado, vas a recibir un enlace para restablecer tu contraseña."
        });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request)
    {
        await _service.ResetPasswordAsync(request);

        return Ok(new
        {
            message = "La contraseña se actualizó correctamente."
        });
    }
}