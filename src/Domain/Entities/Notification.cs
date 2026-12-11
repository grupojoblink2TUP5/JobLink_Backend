using Domain.Enums;

namespace Domain.Entities
{
    public class Notification
    {
        public int Id { get; private set; }
        public string? Title { get; private set; }
        public string? Message { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public bool IsRead { get; private set; }
        public NotificationType Type { get; private set; }
        public string? Link { get; private set; }

        // Relación
        public int UserId { get; private set; }

        public int? ApplicationHistoryId { get; private set; }

        public Notification(
            string? message,
            string? title,
            int userId,
            NotificationType type = NotificationType.General,
            string? link = null,
            int? applicationHistoryId = null)
        {
            Message = message;
            Title = title;
            UserId = userId;
            Type = type;
            Link = link;
            ApplicationHistoryId = applicationHistoryId;
            CreatedAt = DateTime.UtcNow;
            IsRead = false;
        }

        public void UpdateMessage(string? message)
        {
            Message = message;
        }

        public void SetReadStatus(bool isRead)
        {
            IsRead = isRead;
        }

        public void MarkAsRead()
        {
            IsRead = true;
        }
    }
}