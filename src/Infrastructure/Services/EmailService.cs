using Application.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IConfiguration configuration,
        ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendPasswordResetEmailAsync(
        string to,
        string resetLink)
    {
        var settings = _configuration.GetSection("EmailSettings");

        var senderEmail = settings["SenderEmail"]?.Trim();
        var password = settings["Password"]?.Trim();

        var logOnly =
            string.Equals(
                settings["LogResetLinkOnly"],
                "true",
                StringComparison.OrdinalIgnoreCase);

        if (logOnly ||
            string.IsNullOrWhiteSpace(senderEmail) ||
            string.IsNullOrWhiteSpace(password))
        {
            _logger.LogWarning(
                "No se envió el correo de restablecimiento: faltan credenciales de " +
                "EmailSettings o LogResetLinkOnly está activo. " +
                "Enlace para {Email}: {ResetLink}",
                to,
                resetLink);

            return;
        }

        var host = settings["Host"] ?? "smtp.gmail.com";
        var port = int.TryParse(settings["Port"], out var parsedPort)
            ? parsedPort
            : 587;
        var senderName = settings["SenderName"] ?? "JobLink";

        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(senderName, senderEmail));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = "Restablecé tu contraseña - JobLink";

        message.Body = new BodyBuilder
        {
            HtmlBody = $"""
                <p>Hola,</p>
                <p>Recibimos una solicitud para restablecer la contraseña de tu cuenta en JobLink.</p>
                <p>Hacé clic en el siguiente enlace para elegir una nueva contraseña. El enlace expira en 15 minutos.</p>
                <p><a href="{resetLink}">Restablecer contraseña</a></p>
                <p>Si no solicitaste este cambio, podés ignorar este correo.</p>
                """,
            TextBody = $"""
                Hola,

                Recibimos una solicitud para restablecer la contraseña de tu cuenta en JobLink.

                Abrí el siguiente enlace para elegir una nueva contraseña. El enlace expira en 15 minutos:

                {resetLink}

                Si no solicitaste este cambio, podés ignorar este correo.
                """
        }.ToMessageBody();

        using var client = new SmtpClient();

        await client.ConnectAsync(
            host,
            port,
            SecureSocketOptions.Auto);

        await client.AuthenticateAsync(senderEmail, password);

        await client.SendAsync(new SmtpSendRequest(message));

        await client.DisconnectAsync(true);
    }
}
