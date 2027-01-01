
namespace FileManagement.Application.Interfaces;

public interface IBlobStorageService
{
    Task<BlobUploadTicket> GenerateUploadSasAsync(
        string fileName,
        string contentType,
        long fileSize,
        string ownerId,
        CancellationToken cancellationToken);

    Task<BlobVerificationResult> VerifyUploadAsync(
        string blobName,
        long expectedSize,
        CancellationToken cancellationToken);
}

public sealed record BlobUploadTicket(
    string BlobName,
    Uri UploadUrl,
    DateTimeOffset ExpiresAt,
    string ContentType,
    long MaxFileSizeBytes);

public sealed record BlobVerificationResult(
    bool Exists,
    long FileSize,
    string ContentType,
    string ETag);
