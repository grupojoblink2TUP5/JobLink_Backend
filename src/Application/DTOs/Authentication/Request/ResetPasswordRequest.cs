namespace Application.DTOs.Authentication.Request;

public class ResetPasswordRequest
{
    public string? Token { get; set; }

    public string? NewPassword { get; set; }
}
