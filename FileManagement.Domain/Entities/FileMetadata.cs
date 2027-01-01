using FileManagement.Domain.Enums;

namespace FileManagement.Domain.Entities;

public class FileMetadata
{
    public Guid Id { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string BlobName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public string? ETag { get; set; }

    public FileStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ModifiedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public Guid UploadSessionId { get; set; }

    public UploadSession UploadSession { get; set; } = null!;
}