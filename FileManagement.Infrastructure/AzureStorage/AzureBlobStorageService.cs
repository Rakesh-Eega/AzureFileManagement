
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using FileManagement.Application.Interfaces;
using FileManagement.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace FileManagement.Infrastructure.Services;

public sealed class AzureBlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly BlobContainerClient _containerClient;
    private readonly AzureStorageOptions _options;

    public AzureBlobStorageService(
        BlobServiceClient blobServiceClient,
        IOptions<AzureStorageOptions> options)
    {
        _blobServiceClient = blobServiceClient;
        _options = options.Value;

        _containerClient =
            _blobServiceClient.GetBlobContainerClient(
                _options.ContainerName);
    }

    public async Task<BlobUploadTicket> GenerateUploadSasAsync(
        string blobName,
        string contentType,
        long fileSize,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(blobName))
            throw new ArgumentException("Blob name is required.");

        if (fileSize <= 0 ||
            fileSize > _options.MaxFileSizeBytes)
        {
            throw new ArgumentException("Invalid file size.");
        }

        // Get the Blob client for the server-generated blob name.
        var blobClient = _containerClient.GetBlobClient(blobName);

        var now = DateTimeOffset.UtcNow;

        // Allow a small clock-skew buffer.
        var startsOn = now.AddMinutes(-5);

        var sasExpiresOn =
            now.AddMinutes(_options.SasExpiryMinutes);

        var delegationKeyExpiresOn =
            now.AddHours(_options.DelegationKeyValidityHours);

        // Delegation key must remain valid for the SAS lifetime.
        if (delegationKeyExpiresOn < sasExpiresOn)
        {
            delegationKeyExpiresOn = sasExpiresOn.AddMinutes(5);
        }

        // Request a User Delegation Key from Azure Storage.
        var delegationKeyResponse =
            await _blobServiceClient.GetUserDelegationKeyAsync(
                startsOn,
                delegationKeyExpiresOn,
                cancellationToken);

        var delegationKey = delegationKeyResponse.Value;

        // Generate SAS with create and write permissions.
        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = _options.ContainerName,
            BlobName = blobName,
            Resource = "b",
            StartsOn = startsOn,
            ExpiresOn = sasExpiresOn,
            Protocol = SasProtocol.Https,
            ContentType = contentType
        };

        sasBuilder.SetPermissions(
            BlobSasPermissions.Create |
            BlobSasPermissions.Write);

        // Generate User Delegation SAS URL.
        var uploadUrl = blobClient.GenerateUserDelegationSasUri(
            sasBuilder,
            delegationKey);

        return new BlobUploadTicket(
            blobName,
            uploadUrl,
            sasExpiresOn,
            contentType,
            _options.MaxFileSizeBytes
        );
    }

    public async Task<BlobVerificationResult> VerifyUploadAsync(
        string blobName,
        CancellationToken cancellationToken)
    {
        var blobClient =
            _containerClient.GetBlobClient(blobName);

        // Check whether the uploaded Blob exists.
        var existsResponse =
            await blobClient.ExistsAsync(cancellationToken);

        if (!existsResponse.Value)
        {
            return new BlobVerificationResult(
                false,
                0,
                string.Empty,
                string.Empty);
        }

        // Read actual Blob properties from Azure Storage.
        var propertiesResponse =
            await blobClient.GetPropertiesAsync(
                cancellationToken: cancellationToken);

        var properties = propertiesResponse.Value;

        return new BlobVerificationResult(
            true,
            properties.ContentLength,
            properties.ContentType ?? string.Empty,
            properties.ETag.ToString()
        );
    }

    public async Task DeleteBlobAsync(
        string blobName,
        CancellationToken cancellationToken)
    {
        var blobClient =
            _containerClient.GetBlobClient(blobName);

        await blobClient.DeleteIfExistsAsync(
            DeleteSnapshotsOption.IncludeSnapshots,
            cancellationToken: cancellationToken);
    }

    public async Task<Uri> GenerateDownloadSasAsync(
    string blobName,
    CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(blobName))
            throw new ArgumentException("Blob name is required.");

        var blobClient = _containerClient.GetBlobClient(blobName);

        var exists = await blobClient.ExistsAsync(cancellationToken);

        if (!exists.Value)
            throw new FileNotFoundException("Blob not found.");

        var now = DateTimeOffset.UtcNow;

        var startsOn = now.AddMinutes(-5);

        var expiresOn = now.AddMinutes(10);

        var delegationKeyResponse =
            await _blobServiceClient.GetUserDelegationKeyAsync(
                startsOn,
                expiresOn.AddMinutes(5),
                cancellationToken);

        var delegationKey = delegationKeyResponse.Value;

        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = _options.ContainerName,
            BlobName = blobName,
            Resource = "b",
            StartsOn = startsOn,
            ExpiresOn = expiresOn,
            Protocol = SasProtocol.Https
        };

        // Read-only permission.
        sasBuilder.SetPermissions(BlobSasPermissions.Read);

        return blobClient.GenerateUserDelegationSasUri(
            sasBuilder,
            delegationKey);
    }
}
