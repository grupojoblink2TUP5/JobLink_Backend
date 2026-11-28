using Domain.Enums;

namespace Application.DTOs.Notification.Request;

public class CreateNotificationRequest
{
    public string? Title { get; set; }
    public string? Message { get; set; }
    public int UserId { get; set; }
    public NotificationType Type { get; set; } = NotificationType.General;
    public string? Link { get; set; }
    public int? ApplicationHistoryId { get; set; }
}
