using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Application.Interfaces;
using Application.DTOs.Application.Request;
using Domain.Exceptions;

namespace Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ApplicationController : ControllerBase
    {
        private readonly IApplicationService _applicationService;

        public ApplicationController(IApplicationService applicationService)
        {
            _applicationService = applicationService;
        }

        [Authorize(Roles = "Recruiter,Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            if (User.IsInRole("Recruiter"))
            {
                var recruiterId = GetCurrentUserId();

                if (recruiterId is null)
                    return Unauthorized();

                var ownedApplications =
                    await _applicationService.GetApplicationsByRecruiterAsync(recruiterId.Value);

                return Ok(ownedApplications);
            }

            var applications = await _applicationService.GetAllApplicationsAsync();
            return Ok(applications);
        }

        [Authorize(Roles = "Recruiter,Admin,Candidate")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById([FromRoute] int id)
        {
            var application = await _applicationService.GetApplicationByIdAsync(id);

            if (User.IsInRole("Candidate") && !IsCurrentUser(application.UserId))
                return Forbid();

            if (User.IsInRole("Recruiter"))
            {
                var recruiterId = GetCurrentUserId();

                if (recruiterId is null)
                    return Unauthorized();

                if (!await _applicationService.RecruiterOwnsApplicationAsync(id, recruiterId.Value))
                    return Forbid();
            }

            return Ok(application);
        }

        [Authorize(Roles = "Recruiter,Admin,Candidate")]
        [HttpGet("user/{userId:int}")]
        public async Task<IActionResult> GetByUserId([FromRoute] int userId)
        {
            if (User.IsInRole("Candidate") && !IsCurrentUser(userId))
                return Forbid();

            if (User.IsInRole("Recruiter"))
            {
                var recruiterId = GetCurrentUserId();

                if (recruiterId is null)
                    return Unauthorized();

                var ownedApplications =
                    await _applicationService.GetApplicationsByRecruiterAsync(recruiterId.Value);

                return Ok(ownedApplications.Where(application => application.UserId == userId));
            }

            try
            {
                var applications = await _applicationService.GetApplicationsByUserIdAsync(userId);
                return Ok(applications);
            }
            catch (NotFoundException)
            {
                return NotFound();
            }
        }

        [Authorize(Roles = "Recruiter,Admin")]
        [HttpGet("offer/{offerId:int}")]
        public async Task<IActionResult> GetByOfferId([FromRoute] int offerId)
        {
            if (User.IsInRole("Recruiter"))
            {
                var recruiterId = GetCurrentUserId();

                if (recruiterId is null)
                    return Unauthorized();

                if (!await _applicationService.RecruiterOwnsOfferAsync(offerId, recruiterId.Value))
                    return Forbid();
            }

            var applications = await _applicationService.GetApplicationsByOfferIdAsync(offerId);
            return Ok(applications);
        }

        [Authorize(Roles = "Recruiter,Admin,Candidate")]
        [HttpGet("user/{userId:int}/offer/{offerId:int}")]
        public async Task<IActionResult> GetByUserIdAndOfferId([FromRoute] int userId, [FromRoute] int offerId)
        {
            if (User.IsInRole("Candidate") && !IsCurrentUser(userId))
                return Forbid();

            if (User.IsInRole("Recruiter"))
            {
                var recruiterId = GetCurrentUserId();

                if (recruiterId is null)
                    return Unauthorized();

                if (!await _applicationService.RecruiterOwnsOfferAsync(offerId, recruiterId.Value))
                    return Forbid();
            }

            var application = await _applicationService.GetApplicationByUserIdAndOfferIdAsync(userId, offerId);

            if (application is null)
                return NotFound();

            return Ok(application);
        }

        [Authorize(Roles = "Recruiter,Admin, Candidate")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateApplicationRequest request)
        {
            var userIdClaim = User.FindFirstValue("sub")
                ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdClaim, out var userId))
                return Unauthorized();

            var result = await _applicationService.CreateApplicationAsync(userId, request);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [Authorize(Roles = "Recruiter,Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            if (User.IsInRole("Recruiter"))
            {
                var recruiterId = GetCurrentUserId();

                if (recruiterId is null)
                    return Unauthorized();

                if (!await _applicationService.RecruiterOwnsApplicationAsync(id, recruiterId.Value))
                    return Forbid();
            }

            await _applicationService.DeleteApplicationAsync(id);
            return NoContent();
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
