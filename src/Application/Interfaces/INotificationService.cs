using Application.DTOs.Notification.Request;
using Application.DTOs.Notification.Response;

namespace Application.Interfaces;

public interface INotificationService
{
    List<NotificationResponse> GetAllNotifications();

    NotificationResponse? GetNotificationById(int id);

    List<NotificationResponse> GetNotificationsByUserId(int userId);

    int GetUnreadCountByUserId(int userId);

    NotificationResponse CreateNotification(CreateNotificationRequest request);

    NotificationResponse UpdateNotification(int id, UpdateNotificationRequest request);

    NotificationResponse MarkAsRead(int id, int userId, bool isAdmin = false);

    int MarkAllAsRead(int userId);

    bool DeleteNotification(int id, int userId, bool isAdmin = false);

    void DeleteByApplicationHistoryId(int applicationHistoryId);

    void DeleteByApplicationId(int applicationId);
}
