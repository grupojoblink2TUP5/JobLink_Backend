using System.Security.Claims;
using Application.DTOs.Application.Response;
using Application.DTOs.ApplicationHistory.Request;
using Application.Interfaces;
using Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ApplicationHistoryController : ControllerBase
    {
        private readonly IApplicationHistoryService _applicationHistoryService;
        private readonly IApplicationService _applicationService;

        public ApplicationHistoryController(
            IApplicationHistoryService applicationHistoryService,
            IApplicationService applicationService)
        {
            _applicationHistoryService = applicationHistoryService;
            _applicationService = applicationService;
        }

        [Authorize(Roles = "Recruiter,Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var applicationHistories = await _applicationHistoryService.GetAllApplicationHistoriesAsync();

            if (User.IsInRole("Recruiter"))
            {
                var recruiterId = GetCurrentUserId();

                if (recruiterId is null)
                    return Unauthorized();

                var ownedApplications =
                    await _applicationService.GetApplicationsByRecruiterAsync(recruiterId.Value);

                var ownedApplicationIds = ownedApplications
                    .Select(application => application.Id)
                    .ToHashSet();

                applicationHistories = applicationHistories
                    .Where(history => ownedApplicationIds.Contains(history.ApplicationId))
                    .ToList();
            }

            return Ok(applicationHistories);
        }

        [Authorize(Roles = "Recruiter,Admin,Candidate")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById([FromRoute] int id)
        {
            var applicationHistory = await _applicationHistoryService.GetApplicationHistoryByIdAsync(id);

            var forbidden = await GetAccessResultAsync(applicationHistory.ApplicationId);

            if (forbidden is IActionResult result)
                return result;

            if (User.IsInRole("Candidate") && !applicationHistory.VisibleToCandidate)
                return Forbid();

            return Ok(applicationHistory);
        }

        [Authorize]
        [HttpGet("application/{applicationId:int}")]
        public async Task<IActionResult> GetByApplicationId([FromRoute] int applicationId)
        {
            var application = await GetApplicationOrNullAsync(applicationId);

            if (application is null)
                return NotFound();

            if (User.IsInRole("Candidate") && !IsCurrentUser(application.UserId))
                return Forbid();

            if (User.IsInRole("Recruiter"))
            {
                var recruiterId = GetCurrentUserId();

                if (recruiterId is null)
                    return Unauthorized();

                if (!await _applicationService.RecruiterOwnsApplicationAsync(applicationId, recruiterId.Value))
                    return Forbid();
            }

            var applicationHistories =
                await _applicationHistoryService.GetApplicationHistoriesByApplicationIdAsync(applicationId);

            if (User.IsInRole("Candidate"))
            {
                applicationHistories = applicationHistories
                    .Where(history => history.VisibleToCandidate)
                    .ToList();
            }

            return Ok(applicationHistories);
        }

        [Authorize(Roles = "Recruiter,Admin")]
        [HttpPost("application/{applicationId:int}")]
        public async Task<IActionResult> Create(
            [FromRoute] int applicationId,
            [FromBody] CreateApplicationHistoryRequest request
        )
        {
            var forbidden = await GetAccessResultAsync(applicationId);

            if (forbidden is IActionResult result)
                return result;

            var currentUserId = GetCurrentUserId();

            if (currentUserId is null)
                return Unauthorized();

            request.ChangedByRecruiterId = currentUserId.Value;

            var response = await _applicationHistoryService.CreateApplicationHistoryAsync(
                applicationId,
                request
            );

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.Id },
                response
            );
        }

        [Authorize(Roles = "Recruiter,Admin")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(
            [FromRoute] int id,
            [FromBody] UpdateApplicationHistoryRequest request
        )
        {
            var existing = await _applicationHistoryService.GetApplicationHistoryByIdAsync(id);

            var forbidden = await GetAccessResultAsync(existing.ApplicationId);

            if (forbidden is IActionResult result)
                return result;

            var response = await _applicationHistoryService.UpdateApplicationHistoryAsync(id, request);
            return Ok(response);
        }

        [Authorize(Roles = "Recruiter,Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            var existing = await _applicationHistoryService.GetApplicationHistoryByIdAsync(id);

            var forbidden = await GetAccessResultAsync(existing.ApplicationId);

            if (forbidden is IActionResult result)
                return result;

            await _applicationHistoryService.DeleteApplicationHistoryAsync(id);
            return NoContent();
        }

        private async Task<IActionResult?> GetAccessResultAsync(int applicationId)
        {
            var application = await GetApplicationOrNullAsync(applicationId);

            if (application is null)
                return NotFound();

            if (User.IsInRole("Recruiter"))
            {
                var recruiterId = GetCurrentUserId();

                if (recruiterId is null)
                    return Unauthorized();

                if (!await _applicationService.RecruiterOwnsApplicationAsync(applicationId, recruiterId.Value))
                    return Forbid();
            }

            if (User.IsInRole("Candidate") && !IsCurrentUser(application.UserId))
                return Forbid();

            return null;
        }

        private async Task<ApplicationResponse?> GetApplicationOrNullAsync(int applicationId)
        {
            try
            {
                return await _applicationService.GetApplicationByIdAsync(applicationId);
            }
            catch (NotFoundException)
            {
                return null;
            }
        }

        private int? GetCurrentUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub");

            return int.TryParse(value, out var id) ? id : null;
        }

        private bool IsCurrentUser(int userId)
        {
            var currentUserId = GetCurrentUserId();

            return currentUserId.HasValue && currentUserId.Value == userId;
        }
    }
}
