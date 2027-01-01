namespace FileManagement.Application.DTOs.Uploads;

public sealed record InitiateUploadResponse(
    Guid UploadSessionId,
    string BlobName,
    string UploadUrl,
    DateTimeOffset ExpiresAt
);