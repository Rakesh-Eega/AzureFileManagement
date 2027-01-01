namespace FileManagement.Application.DTOs.Uploads;

public sealed record CompleteUploadRequest(
    Guid UploadSessionId
);