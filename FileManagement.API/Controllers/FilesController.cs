using FileManagement.Application.DTOs.Files;
using FileManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;
using System.Security.Claims;

namespace FileManagement.API.Controllers;

[ApiController]
[Route("api/files")]
[Authorize]
[RequiredScope("Files.ReadWrite")]
public sealed class FilesController : ControllerBase
{
    private const string ObjectIdClaim =
        "http://schemas.microsoft.com/identity/claims/objectidentifier";

    private readonly IFileManagementService _fileManagementService;

    public FilesController(
        IFileManagementService fileManagementService)
    {
        _fileManagementService = fileManagementService;
    }

    private string GetOwnerId()
    {
        var ownerId = User.FindFirstValue(ObjectIdClaim);

        if (string.IsNullOrWhiteSpace(ownerId))
            throw new UnauthorizedAccessException(
                "User object identifier is missing.");

        return ownerId;
    }

    [HttpGet]
    public async Task<IActionResult> GetFiles(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? contentType = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _fileManagementService.GetFilesAsync(
            GetOwnerId(),
            pageNumber,
            pageSize,
            search,
            contentType,
            status,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetFile(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _fileManagementService.GetFileByIdAsync(
            id,
            GetOwnerId(),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _fileManagementService.GetDownloadUrlAsync(
            id,
            GetOwnerId(),
            cancellationToken);

        return Ok(result);
    }

    [HttpPatch("{id:guid}/rename")]
    public async Task<IActionResult> Rename(
        Guid id,
        [FromBody] RenameFileRequest request,
        CancellationToken cancellationToken)
    {
        await _fileManagementService.RenameFileAsync(
            id,
            GetOwnerId(),
            request,
            cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _fileManagementService.DeleteFileAsync(
            id,
            GetOwnerId(),
            cancellationToken);

        return NoContent();
    }
}