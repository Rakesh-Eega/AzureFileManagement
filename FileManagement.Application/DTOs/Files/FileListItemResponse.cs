namespace FileManagement.Application.DTOs.Files;

public sealed record FileListItemResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long FileSize,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ModifiedAt
);