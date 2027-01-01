using FileManagement.Application.DTOs.Files;

namespace FileManagement.Application.Interfaces;

public interface IFileManagementService
{
    Task<PagedResponse<FileListItemResponse>> GetFilesAsync(
        string ownerId,
        int pageNumber,
        int pageSize,
        string? search,
        string? contentType,
        string? status,
        CancellationToken cancellationToken);

    Task<FileDetailsResponse> GetFileByIdAsync(
        Guid fileId,
        string ownerId,
        CancellationToken cancellationToken);

    Task<DownloadFileResponse> GetDownloadUrlAsync(
        Guid fileId,
        string ownerId,
        CancellationToken cancellationToken);

    Task RenameFileAsync(
        Guid fileId,
        string ownerId,
        RenameFileRequest request,
        CancellationToken cancellationToken);

    Task DeleteFileAsync(
        Guid fileId,
        string ownerId,
        CancellationToken cancellationToken);
}