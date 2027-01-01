namespace FileManagement.Application.DTOs.Uploads;

public sealed record InitiateUploadRequest(
    string FileName,
    string ContentType,
    long FileSize
);