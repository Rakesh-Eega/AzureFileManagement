namespace FileManagement.Application.DTOs.Uploads;

public sealed record CompleteUploadResponse(
    Guid FileId,
    string FileName,
    long FileSize,
    string ContentType,
    string Status,
    DateTimeOffset CreatedAt
);