namespace FileManagement.Application.DTOs.Files;

public sealed record DownloadFileResponse(
    string FileName,
    string DownloadUrl,
    DateTimeOffset ExpiresAt
);