using FileManagement.Domain.Enums;

namespace FileManagement.Domain.Entities;

public class UploadSession
{
    public Guid Id { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public string BlobName { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long ExpectedSize { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public UploadSessionStatus Status { get; set; }
        = UploadSessionStatus.Pending;

    public byte[] RowVersion { get; set; } = [];

    public FileMetadata? FileMetadata { get; set; }
}