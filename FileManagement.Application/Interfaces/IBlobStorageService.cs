namespace FileManagement.Application.Interfaces;

public interface IBlobStorageService
{
    Task<BlobUploadTicket> GenerateUploadSasAsync(
        string blobName,
        string contentType,
        long fileSize,
        CancellationToken cancellationToken);

    Task<BlobVerificationResult> VerifyUploadAsync(
        string blobName,
        CancellationToken cancellationToken);

    Task DeleteBlobAsync(
        string blobName,
        CancellationToken cancellationToken);
    Task<Uri> GenerateDownloadSasAsync(
    string blobName,
    CancellationToken cancellationToken);
}

public sealed record BlobUploadTicket(
    string BlobName,
    Uri UploadUrl,
    DateTimeOffset ExpiresAt,
    string ContentType,
    long MaxFileSizeBytes
);

public sealed record BlobVerificationResult(
    bool Exists,
    long FileSize,
    string ContentType,
    string ETag
);