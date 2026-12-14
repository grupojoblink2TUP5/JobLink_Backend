using System.Security.Claims;
using Application.DTOs.JobOffer.Request;
using Application.Interfaces;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

[ApiController]
[Route("api/job-offers")]
public class JobOfferController : ControllerBase
{
    private readonly IJobOfferService _jobOfferService;

    public JobOfferController(
        IJobOfferService jobOfferService)
    {
        _jobOfferService = jobOfferService;
    }

    [Authorize(Roles = "Recruiter,Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateJobOfferRequestDto request)
    {
        if (User.IsInRole("Recruiter"))
        {
            var recruiterId = GetCurrentUserId();

            if (recruiterId is null)
                return Unauthorized();

            request.CreatedByRecruiterId = recruiterId.Value;
        }

        var jobOffer =
            await _jobOfferService.CreateAsync(request);

        return CreatedAtAction(
            nameof(GetById),
            new { id = jobOffer.Id },
            jobOffer);
    }

    [Authorize(Roles = "Recruiter,Admin,Candidate")]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (User.IsInRole("Candidate"))
        {
            return Ok(
                await _jobOfferService
                    .GetOpenOffersAsync());
        }

        if (User.IsInRole("Recruiter"))
        {
            var recruiterId = GetCurrentUserId();

            if (recruiterId is null)
                return Unauthorized();

            return Ok(
                await _jobOfferService
                    .GetByRecruiterIdAsync(recruiterId.Value));
        }

        var offers =
            await _jobOfferService.GetAllAsync();

        return Ok(offers);
    }

    [Authorize(Roles = "Recruiter,Admin,Candidate")]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var offer =
            await _jobOfferService.GetByIdAsync(id);

        if (offer is null)
            return NotFound();

        if (User.IsInRole("Candidate") && offer.Status != JobOfferStatus.Open)
            return NotFound();

        if (User.IsInRole("Recruiter") && !IsOwnedByCurrentRecruiter(offer.CreatedByRecruiterId))
            return Forbid();

        return Ok(offer);
    }

    [Authorize(Roles = "Recruiter,Admin,Candidate")]
    [HttpGet("company/{companyId:int}")]
    public async Task<IActionResult> GetByCompany(
        int companyId)
    {
        var offers =
            await _jobOfferService
                .GetByCompanyIdAsync(
                    companyId,
                    onlyOpen: User.IsInRole("Candidate"));

        if (User.IsInRole("Recruiter"))
        {
            var recruiterId = GetCurrentUserId();

            if (recruiterId is null)
                return Unauthorized();

            offers = offers
                .Where(offer => offer.CreatedByRecruiterId == recruiterId.Value)
                .ToList();
        }

        return Ok(offers);
    }

    [Authorize(Roles = "Recruiter,Admin,Candidate")]
    [HttpGet("open")]
    public async Task<IActionResult> GetOpenOffers()
    {
        var offers =
            await _jobOfferService
                .GetOpenOffersAsync();

        if (User.IsInRole("Recruiter"))
        {
            var recruiterId = GetCurrentUserId();

            if (recruiterId is null)
                return Unauthorized();

            offers = offers
                .Where(offer => offer.CreatedByRecruiterId == recruiterId.Value)
                .ToList();
        }

        return Ok(offers);
    }

    [Authorize(Roles = "Recruiter,Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        UpdateJobOfferRequestDto request)
    {
        if (await GetForbiddenResultAsync(id) is IActionResult forbidden)
            return forbidden;

        await _jobOfferService.UpdateAsync(
            id,
            request);

        return NoContent();
    }

    [Authorize(Roles = "Recruiter,Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (await GetForbiddenResultAsync(id) is IActionResult forbidden)
            return forbidden;

        await _jobOfferService.DeleteAsync(id);

        return NoContent();
    }


    [Authorize(Roles = "Recruiter,Admin")]
    [HttpPatch("{id:int}/close")]
    public async Task<IActionResult> Close(int id)
    {
        if (await GetForbiddenResultAsync(id) is IActionResult forbidden)
            return forbidden;

        await _jobOfferService.CloseAsync(id);

        return NoContent();
    }

    [Authorize(Roles = "Recruiter,Admin")]
    [HttpPatch("{id:int}/pause")]
    public async Task<IActionResult> Pause(int id)
    {
        if (await GetForbiddenResultAsync(id) is IActionResult forbidden)
            return forbidden;

        await _jobOfferService.PauseAsync(id);

        return NoContent();
    }

    [Authorize(Roles = "Recruiter,Admin")]
    [HttpPatch("{id:int}/reopen")]
    public async Task<IActionResult> Reopen(int id)
    {
        if (await GetForbiddenResultAsync(id) is IActionResult forbidden)
            return forbidden;

        await _jobOfferService.ReopenAsync(id);

        return NoContent();
    }

    private async Task<IActionResult?> GetForbiddenResultAsync(int offerId)
    {
        if (!User.IsInRole("Recruiter"))
            return null;

        var offer =
            await _jobOfferService.GetByIdAsync(offerId);

        if (!IsOwnedByCurrentRecruiter(offer.CreatedByRecruiterId))
            return Forbid();

        return null;
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return int.TryParse(value, out var id) ? id : null;
    }

    private bool IsOwnedByCurrentRecruiter(int ownerId)
    {
        var recruiterId = GetCurrentUserId();

        return recruiterId.HasValue && recruiterId.Value == ownerId;
    }
}
