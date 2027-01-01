
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using FileManagement.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace FileManagement.Infrastructure.AzureStorage;

public sealed class AzureBlobStorageService
    : IBlobStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly AzureStorageOptions _options;

    public AzureBlobStorageService(
        BlobServiceClient blobServiceClient,
        IOptions<AzureStorageOptions> options)
    {
        _blobServiceClient = blobServiceClient;
        _options = options.Value;
    }

    public async Task<BlobUploadTicket> GenerateUploadSasAsync(
        string fileName,
        string contentType,
        long fileSize,
        string ownerId,
        CancellationToken cancellationToken)
    {
        ValidateFile(fileName, contentType, fileSize);

        var containerClient =
            _blobServiceClient.GetBlobContainerClient(
                _options.ContainerName);

        // Unique blob name prevents filename collisions.
        var extension = Path.GetExtension(fileName);

        var blobName =
            $"{ownerId}/{Guid.NewGuid():N}{extension}";

        var blobClient =
            containerClient.GetBlobClient(blobName);

        var now = DateTimeOffset.UtcNow;

        // Obtain a delegation key using Entra credentials.
        var delegationKey =
            await _blobServiceClient.GetUserDelegationKeyAsync(
                now.AddMinutes(-5),
                now.AddHours(
                    _options.DelegationKeyValidityHours),
                cancellationToken);

        var expiresAt =
            now.AddMinutes(_options.SasExpiryMinutes);

        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = _options.ContainerName,
            BlobName = blobName,
            Resource = "b",
            StartsOn = now.AddMinutes(-5),
            ExpiresOn = expiresAt,
            Protocol = SasProtocol.Https
        };

        // Only allow creation and writing.
        sasBuilder.SetPermissions(
            BlobSasPermissions.Create |
            BlobSasPermissions.Write);

        // Generate SAS using the delegation key.
        var sasUri = new BlobUriBuilder(blobClient.Uri)
        {
            Sas = sasBuilder.ToSasQueryParameters(
                delegationKey,
                _blobServiceClient.AccountName)
        }.ToUri();

        return new BlobUploadTicket(
            blobName,
            sasUri,
            expiresAt,
            contentType,
            _options.MaxFileSizeBytes);
    }

    public async Task<BlobVerificationResult> VerifyUploadAsync(
        string blobName,
        long expectedSize,
        CancellationToken cancellationToken)
    {
        var containerClient =
            _blobServiceClient.GetBlobContainerClient(
                _options.ContainerName);

        var blobClient =
            containerClient.GetBlobClient(blobName);

        var properties =
            await blobClient.GetPropertiesAsync(
                cancellationToken: cancellationToken);

        var actualSize = properties.Value.ContentLength;

        if (actualSize != expectedSize)
        {
            throw new InvalidOperationException(
                "Uploaded file size does not match expected size.");
        }

        return new BlobVerificationResult(
            true,
            actualSize,
            properties.Value.ContentType,
            properties.Value.ETag.ToString());
    }

    private void ValidateFile(
        string fileName,
        string contentType,
        long fileSize)
    {
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName != Path.GetFileName(fileName) ||
            fileName.Length > 255)
        {
            throw new ArgumentException(
                "Invalid file name.");
        }

        if (fileSize <= 0 ||
            fileSize > _options.MaxFileSizeBytes)
        {
            throw new ArgumentException(
                "File size is not allowed.");
        }

        if (!_options.AllowedContentTypes.Contains(
            contentType,
            StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "File content type is not allowed.");
        }
    }
}
