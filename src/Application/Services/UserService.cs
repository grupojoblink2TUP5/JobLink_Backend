using System.Net.Mail;
using Application.DTOs.Notification.Request;
using Application.DTOs.User.Request;
using Application.DTOs.User.Response;
using Application.Interfaces;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Interfaces;
using Domain.Enums;

namespace Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _repository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly INotificationService _notificationService;

    public UserService(
        IUserRepository repository,
        IPasswordHasher passwordHasher,
        INotificationService notificationService)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
        _notificationService = notificationService;
    }

    public async Task<List<UserResponse>> GetAllUsersAsync()
    {
        var users =
            await _repository.GetAllAsync();

        return users
            .Select(MapToResponse)
            .ToList();
    }

    public async Task<UserResponse> GetUserByIdAsync(int id)
    {
        var user =
            await GetUserOrThrowAsync(id);

        return MapToResponse(user);
    }

    public async Task<UserResponse> CreateUserAsync(
        CreateUserRequest request)
    {
        ValidateUser(request);

        var existingUser =
            await _repository.GetByEmailAsync(
                request.Email!);

        if (existingUser is not null)
        {
            throw new UserAlreadyExistsException(
                request.Email!);
        }

        var hashedPassword = _passwordHasher.HashPassword(request.Password!);

        var user = new User(
        request.FirstName!,
        request.LastName!,
        request.Email!,
        hashedPassword,
        UserRole.Candidate);

        await _repository.AddAsync(user);

        await _repository.SaveChangesAsync();

        await NotifyAdminsAboutRecruiterRequestAsync(
            user,
            request.WantsToBeRecruiter);

        return MapToResponse(user);
    }

    private async Task NotifyAdminsAboutRecruiterRequestAsync(
        User user,
        bool wantsToBeRecruiter)
    {
        if (!wantsToBeRecruiter)
            return;

        var admins = (await _repository.GetAllAsync())
            .Where(admin => admin.Role == UserRole.Admin && admin.Status);

        foreach (var admin in admins)
        {
            _notificationService.CreateNotification(new CreateNotificationRequest
            {
                UserId = admin.Id,
                Title = "Solicitud de rol de reclutador",
                Message = $"{user.FirstName} {user.LastName} ({user.Email}) se registró y solicitó ser reclutador. Revisá su perfil para asignarle el rol.",
                Type = NotificationType.RecruiterRequest,
                Link = $"/manage/users/{user.Id}"
            });
        }
    }

    public async Task<UserResponse> UpdateUserAsync(
        int id,
        UpdateUserRequest request)
    {
        var user =
            await GetUserOrThrowAsync(id);

        ValidateUser(request);

        var existingUser =
            await _repository.GetByEmailAsync(
                request.Email!);

        if (existingUser is not null &&
            existingUser.Id != user.Id)
        {
            throw new UserAlreadyExistsException(
                request.Email!);
        }

        var hashedPassword = !string.IsNullOrWhiteSpace(request.Password)
            ? _passwordHasher.HashPassword(request.Password)
            : null;

        user.Update(
            request.FirstName,
            request.LastName,
            request.Email,
            hashedPassword);

        await _repository.UpdateAsync(user);

        await _repository.SaveChangesAsync();

        return MapToResponse(user);
    }

    public async Task<UserResponse> UpdatePasswordAsync(
        int id,
        UpdateUserPasswordRequest request)
    {
        var user =
            await GetUserOrThrowAsync(id);

        if (string.IsNullOrWhiteSpace(request.Password))
            throw new FieldRequiredException(
                nameof(request.Password));

        var hashedPassword = _passwordHasher.HashPassword(request.Password);

        user.UpdatePassword(hashedPassword);

        await _repository.UpdateAsync(user);

        await _repository.SaveChangesAsync();

        return MapToResponse(user);
    }

    public async Task<bool> EmailExistsAsync(
        string email,
        int? excludeUserId)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var existingUser =
            await _repository.GetByEmailAsync(
                email);

        return existingUser is not null &&
            existingUser.Id != excludeUserId;
    }

    public async Task<UserResponse> ActivateAsync(int id)
    {
        var user =
            await GetUserOrThrowAsync(id);

        user.Activate();

        await _repository.UpdateAsync(user);

        await _repository.SaveChangesAsync();

        return MapToResponse(user);
    }

    public async Task<UserResponse> DeactivateAsync(int id)
    {
        var user =
            await GetUserOrThrowAsync(id);

        if (user.Role == UserRole.Admin)
        {
            throw new AdminCannotBeDeactivatedException();
        }

        user.Deactivate();

        await _repository.UpdateAsync(user);

        await _repository.SaveChangesAsync();

        return MapToResponse(user);
    }

    private async Task<User> GetUserOrThrowAsync(int id)
    {
        var user =
            await _repository.GetByIdAsync(id);

        if (user is null)
        {
            throw new NotFoundException(
                nameof(User),
                id);
        }

        return user;
    }

    private static void ValidateUser(
        CreateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName))
            throw new FieldRequiredException(
                nameof(request.FirstName));

        if (string.IsNullOrWhiteSpace(request.LastName))
            throw new FieldRequiredException(
                nameof(request.LastName));

        if (string.IsNullOrWhiteSpace(request.Email))
            throw new FieldRequiredException(
                nameof(request.Email));

        if (string.IsNullOrWhiteSpace(request.Password))
            throw new FieldRequiredException(
                nameof(request.Password));

        try
        {
            _ = new MailAddress(request.Email);
        }
        catch
        {
            throw new InvalidEmailException(
                request.Email);
        }
    }

    private static void ValidateUser(
        UpdateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName))
            throw new FieldRequiredException(
                nameof(request.FirstName));

        if (string.IsNullOrWhiteSpace(request.LastName))
            throw new FieldRequiredException(
                nameof(request.LastName));

        if (string.IsNullOrWhiteSpace(request.Email))
            throw new FieldRequiredException(
                nameof(request.Email));

        try
        {
            _ = new MailAddress(request.Email);
        }
        catch
        {
            throw new InvalidEmailException(
                request.Email);
        }
    }

    private static UserResponse MapToResponse(User user)
    {
        return new UserResponse(
            user.Id,
            user.FirstName,
            user.LastName,
            user.Email,
            user.RegistrationDate,
            user.Status,
            user.Role);
    }

    public async Task<UserResponse> UpdateRoleAsync(
    int id,
    UpdateUserRoleRequest request)
    {
        var user =
            await GetUserOrThrowAsync(id);

        user.ChangeRole(request.Role);
        if (!Enum.IsDefined(typeof(UserRole), request.Role))
        {
            throw new InvalidUserRoleException(request.Role);
        }

        if (user.Role == UserRole.Admin &&
            request.Role != UserRole.Admin)
        {
            var adminCount =
                await _repository.CountAdminsAsync();

            if (adminCount == 1)
            {
                throw new Exception("Cannot remove the last admin user.");
            }
        }

        await _repository.UpdateAsync(user);

        await _repository.SaveChangesAsync();

        return MapToResponse(user);
    }
}