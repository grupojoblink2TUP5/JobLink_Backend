using Application.DTOs.Notification.Request;
using Application.DTOs.Notification.Response;
using Application.Interfaces;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Interfaces;

namespace Application.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _repository;

    public NotificationService(INotificationRepository repository)
    {
        _repository = repository;
    }

    public List<NotificationResponse> GetAllNotifications()
    {
        return _repository
            .GetAll()
            .Select(MapToResponse)
            .ToList();
    }

    public NotificationResponse? GetNotificationById(int id)
    {
        var notification = _repository.GetById(id);

        return notification is null ? null : MapToResponse(notification);
    }

    public List<NotificationResponse> GetNotificationsByUserId(int userId)
    {
        return _repository
            .GetByUserId(userId)
            .Select(MapToResponse)
            .ToList();
    }

    public int GetUnreadCountByUserId(int userId)
    {
        return _repository.GetUnreadCountByUserId(userId);
    }

    public NotificationResponse CreateNotification(CreateNotificationRequest request)
    {
        var notification = new Notification(
            request.Message,
            request.Title,
            request.UserId,
            request.Type,
            request.Link,
            request.ApplicationHistoryId
        );

        _repository.Create(notification);
        _repository.SaveChanges();

        return MapToResponse(notification);
    }

    public NotificationResponse UpdateNotification(int id, UpdateNotificationRequest request)
    {
        var notification = _repository.GetById(id);

        if (notification == null)
        {
            throw new NotFoundException(
                nameof(Notification),
                id);
        }

        notification.UpdateMessage(request.Message);
        notification.SetReadStatus(request.IsRead);

        _repository.Update(notification);
        _repository.SaveChanges();

        return MapToResponse(notification);
    }

    public NotificationResponse MarkAsRead(int id, int userId, bool isAdmin = false)
    {
        var notification = _repository.GetById(id);

        if (notification == null)
        {
            throw new NotFoundException(
                nameof(Notification),
                id);
        }

        if (!isAdmin && notification.UserId != userId)
        {
            throw new ForbiddenException();
        }

        if (!notification.IsRead)
        {
            notification.MarkAsRead();
            _repository.Update(notification);
            _repository.SaveChanges();
        }

        return MapToResponse(notification);
    }

    public int MarkAllAsRead(int userId)
    {
        var count = _repository.MarkAllAsRead(userId);

        if (count > 0)
        {
            _repository.SaveChanges();
        }

        return count;
    }

    public bool DeleteNotification(int id, int userId, bool isAdmin = false)
    {
        var notification = _repository.GetById(id);

        if (notification == null)
        {
            return false;
        }

        if (!isAdmin && notification.UserId != userId)
        {
            throw new ForbiddenException();
        }

        _repository.Delete(notification);
        _repository.SaveChanges();

        return true;
    }

    public void DeleteByApplicationHistoryId(int applicationHistoryId)
    {
        _repository.DeleteByApplicationHistoryId(applicationHistoryId);
        _repository.SaveChanges();
    }

    public void DeleteByApplicationId(int applicationId)
    {
        _repository.DeleteByApplicationId(applicationId);
        _repository.SaveChanges();
    }

    private static NotificationResponse MapToResponse(Notification notification)
    {
        return new NotificationResponse(
            notification.Id,
            notification.Title,
            notification.Message,
            notification.CreatedAt,
            notification.IsRead,
            notification.Type.ToString(),
            notification.Link,
            notification.UserId
        );
    }
}
