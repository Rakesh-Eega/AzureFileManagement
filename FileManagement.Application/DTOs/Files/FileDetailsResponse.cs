namespace FileManagement.Application.DTOs.Files;

public sealed record FileDetailsResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long FileSize,
    string Status,
    string? ETag,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ModifiedAt
);