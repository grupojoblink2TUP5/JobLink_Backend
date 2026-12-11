using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Application.DTOs.Authentication.Request;
using Application.Interfaces;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Services;

public class AuthenticationService : ICustomAuthenticationService
{
    private const string ResetPasswordPurpose = "password_reset";
    private const string PurposeClaim = "purpose";
    private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromMinutes(15);

    private readonly IUserRepository _repository;
    private readonly IConfiguration _configuration;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IEmailService _emailService;

    public AuthenticationService(
        IUserRepository repository,
        IConfiguration configuration,
        IPasswordHasher passwordHasher,
        IEmailService emailService)
    {
        _repository = repository;
        _configuration = configuration;
        _passwordHasher = passwordHasher;
        _emailService = emailService;
    }

    public async Task<string> AuthenticateAsync(
        AuthenticationRequest request)
    {
        var user =
            await _repository.GetByEmailAsync(
                request.Email!);

        if (user is null || !_passwordHasher.VerifyPassword(request.Password ?? string.Empty, user.Password))
        {
            throw new InvalidCredentialsException();
        }

        if (!user.Status)
        {
            throw new UserInactiveException(user.Email);
        }

        return CreateToken(user, TimeSpan.FromHours(1), purpose: null);
    }

    public async Task ForgotPasswordAsync(
        ForgotPasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            throw new FieldRequiredException(nameof(request.Email));

        var user =
            await _repository.GetByEmailAsync(
                request.Email);

        if (user is null || !user.Status)
            return;

        var token = CreateToken(user, ResetTokenLifetime, ResetPasswordPurpose);

        var resetUrl =
            _configuration["Frontend:ResetPasswordUrl"];

        if (string.IsNullOrWhiteSpace(resetUrl))
        {
            throw new InvalidOperationException(
                "Falta configurar 'Frontend:ResetPasswordUrl'. Definilo en " +
                "appsettings.Development.json o con la variable de entorno " +
                "'Frontend__ResetPasswordUrl'.");
        }

        var separator = resetUrl.Contains('?') ? '&' : '?';

        var resetLink =
            $"{resetUrl}{separator}token={Uri.EscapeDataString(token)}";

        await _emailService.SendPasswordResetEmailAsync(
            user.Email,
            resetLink);
    }

    public async Task ResetPasswordAsync(
        ResetPasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            throw new FieldRequiredException(nameof(request.Token));

        if (string.IsNullOrWhiteSpace(request.NewPassword))
            throw new FieldRequiredException(nameof(request.NewPassword));

        var principal = ValidateResetToken(request.Token);

        var purpose = principal.FindFirst(PurposeClaim)?.Value;

        if (purpose != ResetPasswordPurpose)
            throw new InvalidResetTokenException();

        var userId = GetUserId(principal);

        var user =
            await _repository.GetByIdAsync(userId);

        if (user is null || !user.Status)
            throw new InvalidResetTokenException();

        var email = principal.FindFirst(ClaimTypes.Email)?.Value;

        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
            throw new InvalidResetTokenException();

        var hashedPassword =
            _passwordHasher.HashPassword(request.NewPassword);

        user.UpdatePassword(hashedPassword);

        await _repository.UpdateAsync(user);

        await _repository.SaveChangesAsync();
    }

    private string CreateToken(User user, TimeSpan lifetime, string? purpose)
    {
        var securityKey =
            new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    _configuration["Authentication:SecretForKey"]!));

        var credentials =
            new SigningCredentials(
                securityKey,
                SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                user.Id.ToString()),

            new Claim(
                ClaimTypes.Role,
                user.Role.ToString()),

            new Claim(
                ClaimTypes.Email,
                user.Email)
        };

        if (!string.IsNullOrEmpty(purpose))
        {
            claims.Add(new Claim(PurposeClaim, purpose));
        }

        var token = new JwtSecurityToken(
            issuer: _configuration["Authentication:Issuer"],
            audience: _configuration["Authentication:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.Add(lifetime),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }

    private ClaimsPrincipal ValidateResetToken(string token)
    {
        var validationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = _configuration["Authentication:Issuer"],
                ValidAudience = _configuration["Authentication:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(
                        _configuration["Authentication:SecretForKey"]!))
            };

        try
        {
            return new JwtSecurityTokenHandler()
                .ValidateToken(
                    token,
                    validationParameters,
                    out _);
        }
        catch
        {
            throw new InvalidResetTokenException();
        }
    }

    private static int GetUserId(ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(value, out var userId))
            throw new InvalidResetTokenException();

        return userId;
    }
}
