using System.Security.Claims;
using FileManagement.Application.DTOs.Uploads;
using FileManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;

namespace FileManagement.API.Controllers;

[ApiController]
[Route("api/uploads")]
[Authorize]
[RequiredScope("Files.ReadWrite")]
public class UploadsController : ControllerBase
{
    private readonly IFileUploadService _fileUploadService;

    public UploadsController(
        IFileUploadService fileUploadService)
    {
        _fileUploadService = fileUploadService;
    }

    [HttpPost("initiate")]
    public async Task<IActionResult> InitiateUpload(
        [FromBody] InitiateUploadRequest request,
        CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(
            "http://schemas.microsoft.com/identity/claims/objectidentifier");

        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Unauthorized(new
            {
                message = "User object ID claim is missing."
            });
        }

        try
        {
            var result = await _fileUploadService.InitiateUploadAsync(
                request,
                ownerId,
                cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("complete")]
    public async Task<IActionResult> CompleteUpload(
        [FromBody] CompleteUploadRequest request,
        CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(
            "http://schemas.microsoft.com/identity/claims/objectidentifier");

        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Unauthorized(new
            {
                message = "User object ID claim is missing."
            });
        }

        try
        {
            var result = await _fileUploadService.CompleteUploadAsync(
                request,
                ownerId,
                cancellationToken);

            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}