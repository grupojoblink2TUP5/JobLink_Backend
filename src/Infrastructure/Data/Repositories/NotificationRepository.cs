using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly ApplicationContext _context;

        public NotificationRepository(ApplicationContext context)
        {
            _context = context;
        }

        public List<Notification> GetAll()
        {
            return _context.Notifications
                .OrderByDescending(n => n.CreatedAt)
                .ToList();
        }

        public Notification? GetById(int id)
        {
            return _context.Notifications.FirstOrDefault(n => n.Id == id);
        }

        public List<Notification> GetByUserId(int userId)
        {
            return _context.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ToList();
        }

        public int GetUnreadCountByUserId(int userId)
        {
            return _context.Notifications
                .Count(n => n.UserId == userId && !n.IsRead);
        }

        public int MarkAllAsRead(int userId)
        {
            var notifications = _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToList();

            notifications.ForEach(notification => notification.MarkAsRead());

            return notifications.Count;
        }

        public Notification Create(Notification notification)
        {
            _context.Notifications.Add(notification);

            return notification;
        }

        public void Update(Notification notification)
        {
            _context.Notifications.Update(notification);
        }

        public void Delete(Notification notification)
        {
            _context.Notifications.Remove(notification);
        }

        public void DeleteByApplicationHistoryId(int applicationHistoryId)
        {
            var notifications = _context.Notifications
                .Where(n => n.ApplicationHistoryId == applicationHistoryId)
                .ToList();

            _context.Notifications.RemoveRange(notifications);
        }

        public void DeleteByApplicationId(int applicationId)
        {
            var link = $"/applications/{applicationId}";

            var notifications = _context.Notifications
                .Where(n => n.Link == link)
                .ToList();

            _context.Notifications.RemoveRange(notifications);
        }

        public void SaveChanges()
        {
            _context.SaveChanges();
        }
    }
}
