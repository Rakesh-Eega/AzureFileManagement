
using FileManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FileManagement.API.Controllers;

[ApiController]
[Route("api/uploads")]
[Authorize]
public sealed class UploadsController : ControllerBase
{
    private readonly IBlobStorageService _blobStorageService;

    public UploadsController(
        IBlobStorageService blobStorageService)
    {
        _blobStorageService = blobStorageService;
    }

    [HttpPost("initiate")]
    public async Task<IActionResult> Initiate(
        [FromBody] InitiateUploadRequest request,
        CancellationToken cancellationToken)
    {
        var ownerId = GetOwnerId();

        if (!Guid.TryParse(ownerId, out _))
        {
            return Unauthorized();
        }

        try
        {
            var ticket =
                await _blobStorageService.GenerateUploadSasAsync(
                    request.FileName,
                    request.ContentType,
                    request.FileSize,
                    ownerId!,
                    cancellationToken);

            return Ok(new
            {
                ticket.BlobName,
                UploadUrl = ticket.UploadUrl.ToString(),
                ticket.ExpiresAt,
                ticket.ContentType,
                ticket.MaxFileSizeBytes
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }

    [HttpPost("complete")]
    public async Task<IActionResult> Complete(
        [FromBody] CompleteUploadRequest request,
        CancellationToken cancellationToken)
    {
        var ownerId = GetOwnerId();

        if (!Guid.TryParse(ownerId, out _))
        {
            return Unauthorized();
        }

        // Ensure users can only verify their own blobs.
        if (string.IsNullOrWhiteSpace(request.BlobName) ||
            !request.BlobName.StartsWith(
                ownerId + "/",
                StringComparison.Ordinal))
        {
            return Forbid();
        }

        try
        {
            var result =
                await _blobStorageService.VerifyUploadAsync(
                    request.BlobName,
                    request.ExpectedSize,
                    cancellationToken);

            return Ok(new
            {
                Message = "Upload verified successfully.",
                result.Exists,
                result.FileSize,
                result.ContentType,
                result.ETag
            });
        }
        catch (Azure.RequestFailedException ex)
            when (ex.Status == 404)
        {
            return NotFound(new
            {
                message = "Uploaded file was not found."
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }

    private string? GetOwnerId()
    {
        return User.FindFirst("oid")?.Value
            ?? User.FindFirst(
                "http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}

public sealed record InitiateUploadRequest(
    string FileName,
    string ContentType,
    long FileSize);

public sealed record CompleteUploadRequest(
    string BlobName,
    long ExpectedSize);
