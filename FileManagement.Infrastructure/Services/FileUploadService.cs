using FileManagement.Application.DTOs.Uploads;
using FileManagement.Application.Interfaces;
using FileManagement.Domain.Entities;
using FileManagement.Domain.Enums;
using FileManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FileManagement.Infrastructure.Services;

public class FileUploadService : IFileUploadService
{
    private const long MaxFileSize =
        5L * 1024 * 1024 * 1024;

    private static readonly HashSet<string> AllowedContentTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "application/pdf",
            "image/jpeg",
            "image/png",
            "text/plain",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
        };

    private readonly FileManagementDbContext _dbContext;
    private readonly IBlobStorageService _blobStorage;
    private readonly ILogger<FileUploadService> _logger;

    public FileUploadService(
        FileManagementDbContext dbContext,
        IBlobStorageService blobStorage,
        ILogger<FileUploadService> logger)
    {
        _dbContext = dbContext;
        _blobStorage = blobStorage;
        _logger = logger;
    }

    public async Task<InitiateUploadResponse> InitiateUploadAsync(
        InitiateUploadRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        ValidateUploadRequest(request);

        // Generate a unique blob name on the server.
        var extension = Path.GetExtension(request.FileName);

        var blobName =
            $"{ownerId}/{Guid.NewGuid():N}{extension}";

        var uploadSession = new UploadSession
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            BlobName = blobName,
            OriginalFileName = Path.GetFileName(request.FileName),
            ContentType = request.ContentType,
            ExpectedSize = request.FileSize,
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(15),
            Status = UploadSessionStatus.Pending
        };

        // Save session before returning the SAS URL.
        _dbContext.UploadSessions.Add(uploadSession);

        await _dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            var ticket = await _blobStorage.GenerateUploadSasAsync(
                blobName,
                request.ContentType,
                request.FileSize,
                cancellationToken);

            return new InitiateUploadResponse(
                uploadSession.Id,
                ticket.BlobName,
                ticket.UploadUrl.ToString(),
                ticket.ExpiresAt
            );
        }
        catch
        {
            uploadSession.Status = UploadSessionStatus.Failed;

            await _dbContext.SaveChangesAsync(cancellationToken);

            throw;
        }
    }

    public async Task<CompleteUploadResponse> CompleteUploadAsync(
        CompleteUploadRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var session = await _dbContext.UploadSessions
            .Include(x => x.FileMetadata)
            .FirstOrDefaultAsync(
                x => x.Id == request.UploadSessionId
                     && x.OwnerId == ownerId,
                cancellationToken);

        if (session is null)
        {
            throw new KeyNotFoundException(
                "Upload session was not found.");
        }

        // Idempotency: return the existing file if already completed.
        if (session.Status == UploadSessionStatus.Completed
            && session.FileMetadata is not null)
        {
            return MapResponse(session.FileMetadata);
        }

        if (session.Status != UploadSessionStatus.Pending)
        {
            throw new InvalidOperationException(
                "Upload session is not in a pending state.");
        }

        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            session.Status = UploadSessionStatus.Expired;

            await _dbContext.SaveChangesAsync(cancellationToken);

            throw new InvalidOperationException(
                "Upload session has expired.");
        }

        var blob = await _blobStorage.VerifyUploadAsync(
            session.BlobName,
            cancellationToken);

        if (!blob.Exists)
        {
            throw new InvalidOperationException(
                "Uploaded file was not found in Blob Storage.");
        }

        // Validate actual uploaded size.
        if (blob.FileSize != session.ExpectedSize ||
            blob.FileSize <= 0 ||
            blob.FileSize > MaxFileSize)
        {
            await _blobStorage.DeleteBlobAsync(
                session.BlobName,
                cancellationToken);

            throw new InvalidOperationException(
                "Uploaded file size is invalid.");
        }

        // Content type is not a security guarantee, but check consistency.
        if (!AllowedContentTypes.Contains(blob.ContentType) ||
            !string.Equals(
                blob.ContentType,
                session.ContentType,
                StringComparison.OrdinalIgnoreCase))
        {
            await _blobStorage.DeleteBlobAsync(
                session.BlobName,
                cancellationToken);

            throw new InvalidOperationException(
                "Uploaded content type is invalid.");
        }

        var now = DateTimeOffset.UtcNow;

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var metadata = new FileMetadata
        {
            Id = Guid.NewGuid(),
            FileName = session.OriginalFileName,
            BlobName = session.BlobName,
            ContentType = blob.ContentType,
            FileSize = blob.FileSize,
            OwnerId = ownerId,
            ETag = blob.ETag,
            Status = FileStatus.Uploaded,
            CreatedAt = now,
            UploadSessionId = session.Id
        };

        _dbContext.FileMetadata.Add(metadata);

        session.Status = UploadSessionStatus.Completed;
        session.CompletedAt = now;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapResponse(metadata);
    }

    private static void ValidateUploadRequest(
        InitiateUploadRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FileName))
        {
            throw new ArgumentException("File name is required.");
        }

        var fileName = Path.GetFileName(request.FileName);

        if (fileName.Length > 255 ||
            fileName != request.FileName ||
            fileName is "." or "..")
        {
            throw new ArgumentException("Invalid file name.");
        }

        if (request.FileSize <= 0 ||
            request.FileSize > MaxFileSize)
        {
            throw new ArgumentException(
                "File size must be between 1 byte and 5 GB.");
        }

        if (!AllowedContentTypes.Contains(request.ContentType))
        {
            throw new ArgumentException(
                "File content type is not supported.");
        }
    }

    private static CompleteUploadResponse MapResponse(
        FileMetadata file)
    {
        return new CompleteUploadResponse(
            file.Id,
            file.FileName,
            file.FileSize,
            file.ContentType,
            file.Status.ToString(),
            file.CreatedAt
        );
    }
}