using Microsoft.AspNetCore.Mvc;
using Application.Interfaces;
using Application.DTOs.Notification.Request;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult GetAll()
        {
            var notifications = _notificationService.GetAllNotifications();

            return Ok(notifications);
        }

        [Authorize]
        [HttpGet("me")]
        public IActionResult GetMine()
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Unauthorized();
            }

            var notifications = _notificationService.GetNotificationsByUserId(userId.Value);

            return Ok(notifications);
        }

        [Authorize]
        [HttpGet("me/unread-count")]
        public IActionResult GetMyUnreadCount()
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Unauthorized();
            }

            var count = _notificationService.GetUnreadCountByUserId(userId.Value);

            return Ok(new { count });
        }

        [Authorize(Roles = "Recruiter,Admin,Candidate")]
        [HttpGet("{id:int}")]
        public IActionResult GetById([FromRoute] int id)
        {
            var notification = _notificationService.GetNotificationById(id);

            if (notification == null)
            {
                return NotFound();
            }

            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Unauthorized();
            }

            if (notification.UserId != userId.Value && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return Ok(notification);
        }

        [Authorize]
        [HttpGet("user/{userId:int}")]
        public IActionResult GetByUserId([FromRoute] int userId)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId is null)
            {
                return Unauthorized();
            }

            if (userId != currentUserId.Value && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            var notifications = _notificationService.GetNotificationsByUserId(userId);

            return Ok(notifications);
        }

        [Authorize(Roles = "Recruiter,Admin")]
        [HttpPost]
        public IActionResult Create([FromBody] CreateNotificationRequest request)
        {
            var result = _notificationService.CreateNotification(request);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result
            );
        }

        [Authorize(Roles = "Recruiter,Admin")]
        [HttpPut("{id:int}")]
        public IActionResult Update(
            [FromRoute] int id,
            [FromBody] UpdateNotificationRequest request
        )
        {
            var result = _notificationService.UpdateNotification(id, request);

            return Ok(result);
        }

        [Authorize]
        [HttpPatch("{id:int}/read")]
        public IActionResult MarkAsRead([FromRoute] int id)
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Unauthorized();
            }

            var result = _notificationService.MarkAsRead(
                id,
                userId.Value,
                User.IsInRole("Admin"));

            return Ok(result);
        }

        [Authorize]
        [HttpPatch("read-all")]
        public IActionResult MarkAllAsRead()
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Unauthorized();
            }

            var updated = _notificationService.MarkAllAsRead(userId.Value);

            return Ok(new { updated });
        }

        [Authorize]
        [HttpDelete("{id:int}")]
        public IActionResult Delete([FromRoute] int id)
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Unauthorized();
            }

            var success = _notificationService.DeleteNotification(
                id,
                userId.Value,
                User.IsInRole("Admin"));

            if (!success)
            {
                return NotFound();
            }

            return NoContent();
        }

        private int? GetCurrentUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub");

            return int.TryParse(value, out var userId) ? userId : null;
        }
    }
}
