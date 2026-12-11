namespace Application.Interfaces;

public interface IEmailService
{
    Task SendPasswordResetEmailAsync(string to, string resetLink);
}
