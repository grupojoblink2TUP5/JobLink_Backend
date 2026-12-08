using Application.DTOs.Authentication.Request;

namespace Application.Interfaces;

public interface ICustomAuthenticationService
{
    Task<string> AuthenticateAsync(
        AuthenticationRequest request);

    Task ForgotPasswordAsync(
        ForgotPasswordRequest request);

    Task ResetPasswordAsync(
        ResetPasswordRequest request);
}
