using FileManagement.Application.DTOs.Files;
using FileManagement.Application.Interfaces;
using FileManagement.Domain.Entities;
using FileManagement.Domain.Enums;
using FileManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FileManagement.Infrastructure.Services;

public sealed class FileManagementService : IFileManagementService
{
    private readonly FileManagementDbContext _dbContext;
    private readonly IBlobStorageService _blobStorageService;

    public FileManagementService(
        FileManagementDbContext dbContext,
        IBlobStorageService blobStorageService)
    {
        _dbContext = dbContext;
        _blobStorageService = blobStorageService;
    }

    public async Task<PagedResponse<FileListItemResponse>> GetFilesAsync(
        string ownerId,
        int pageNumber,
        int pageSize,
        string? search,
        string? contentType,
        string? status,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ownerId))
            throw new UnauthorizedAccessException();

        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<FileMetadata> query = _dbContext.FileMetadata
            .AsNoTracking()
            .Where(x =>
                x.OwnerId == ownerId &&
                x.Status != FileStatus.Deleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();

            query = query.Where(x =>
                x.FileName.Contains(searchTerm));
        }

        if (!string.IsNullOrWhiteSpace(contentType))
        {
            query = query.Where(x =>
                x.ContentType == contentType);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<FileStatus>(
                    status, true, out var parsedStatus) ||
                !Enum.IsDefined(parsedStatus))
            {
                throw new ArgumentException("Invalid file status.");
            }

            query = query.Where(x => x.Status == parsedStatus);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var files = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new FileListItemResponse(
                x.Id,
                x.FileName,
                x.ContentType,
                x.FileSize,
                x.Status.ToString(),
                x.CreatedAt,
                x.ModifiedAt))
            .ToListAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)pageSize);

        return new PagedResponse<FileListItemResponse>(
            files,
            pageNumber,
            pageSize,
            totalCount,
            totalPages);
    }

    public async Task<FileDetailsResponse> GetFileByIdAsync(
        Guid fileId,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var file = await GetOwnedFileAsync(
            fileId, ownerId, cancellationToken);

        return new FileDetailsResponse(
            file.Id,
            file.FileName,
            file.ContentType,
            file.FileSize,
            file.Status.ToString(),
            file.ETag,
            file.CreatedAt,
            file.ModifiedAt);
    }

    public async Task<DownloadFileResponse> GetDownloadUrlAsync(
        Guid fileId,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var file = await GetOwnedFileAsync(
            fileId, ownerId, cancellationToken);

        if (file.Status != FileStatus.Uploaded &&
            file.Status != FileStatus.Available)
        {
            throw new InvalidOperationException(
                "This file is not available for download.");
        }

        var downloadUrl =
            await _blobStorageService.GenerateDownloadSasAsync(
                file.BlobName,
                cancellationToken);

        return new DownloadFileResponse(
            file.FileName,
            downloadUrl.ToString(),
            DateTimeOffset.UtcNow.AddMinutes(10));
    }

    public async Task RenameFileAsync(
        Guid fileId,
        string ownerId,
        RenameFileRequest request,
        CancellationToken cancellationToken)
    {
        var file = await GetOwnedFileAsync(
            fileId, ownerId, cancellationToken);

        if (file.Status == FileStatus.Deleted)
            throw new InvalidOperationException(
                "Deleted files cannot be renamed.");

        var newFileName = request.NewFileName?.Trim();

        if (string.IsNullOrWhiteSpace(newFileName))
            throw new ArgumentException("File name is required.");

        if (newFileName.Length > 255)
            throw new ArgumentException(
                "File name cannot exceed 255 characters.");

        if (newFileName != Path.GetFileName(newFileName) ||
            newFileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new ArgumentException("Invalid file name.");
        }

        file.FileName = newFileName;
        file.ModifiedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteFileAsync(
        Guid fileId,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var file = await GetOwnedFileAsync(
            fileId, ownerId, cancellationToken);

        if (file.Status == FileStatus.Deleted)
            return;

        // Soft delete: keep the Blob and metadata for recovery.
        file.Status = FileStatus.Deleted;
        file.DeletedAt = DateTimeOffset.UtcNow;
        file.ModifiedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<FileMetadata> GetOwnedFileAsync(
        Guid fileId,
        string ownerId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.FileMetadata
            .FirstOrDefaultAsync(
                x => x.Id == fileId && x.OwnerId == ownerId,
                cancellationToken)
            ?? throw new KeyNotFoundException("File not found.");
    }
}