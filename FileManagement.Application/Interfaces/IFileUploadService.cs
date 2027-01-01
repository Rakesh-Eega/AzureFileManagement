using FileManagement.Application.DTOs.Uploads;

namespace FileManagement.Application.Interfaces;

public interface IFileUploadService
{
    Task<InitiateUploadResponse> InitiateUploadAsync(
        InitiateUploadRequest request,
        string ownerId,
        CancellationToken cancellationToken);

    Task<CompleteUploadResponse> CompleteUploadAsync(
        CompleteUploadRequest request,
        string ownerId,
        CancellationToken cancellationToken);
}