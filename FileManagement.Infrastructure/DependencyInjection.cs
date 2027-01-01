using Azure.Core;
using Azure.Identity;
using Azure.Storage.Blobs;
using FileManagement.Application.Interfaces;
using FileManagement.Infrastructure.Configuration;
using FileManagement.Infrastructure.Persistence;
using FileManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        // SQL Server
        var connectionString =
            configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Database connection string is missing.");
        }

        services.AddDbContext<FileManagementDbContext>(
            options => options.UseSqlServer(connectionString));

        // Azure Storage configuration
        services.Configure<AzureStorageOptions>(
            configuration.GetSection(
                AzureStorageOptions.SectionName));

        var storageOptions = configuration
            .GetSection(AzureStorageOptions.SectionName)
            .Get<AzureStorageOptions>()
            ?? throw new InvalidOperationException(
                "Azure Storage configuration is missing.");

        if (!Uri.TryCreate(
                storageOptions.ServiceUri,
                UriKind.Absolute,
                out var serviceUri) ||
            serviceUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "Invalid Azure Storage ServiceUri.");
        }

        if (string.IsNullOrWhiteSpace(storageOptions.ContainerName))
        {
            throw new InvalidOperationException(
                "Azure Storage container name is missing.");
        }

        // Select Azure authentication strategy
        TokenCredential credential;

        if (environment.IsDevelopment())
        {
            credential = new AzureCliCredential(
                new AzureCliCredentialOptions
                {
                    ProcessTimeout = TimeSpan.FromSeconds(60)
                });
        }
        else
        {
            credential = new ManagedIdentityCredential(
                ManagedIdentityId.SystemAssigned);
        }

        // Azure Blob Storage client
        services.AddSingleton(
            _ => new BlobServiceClient(
                serviceUri,
                credential));

        // Application services
        services.AddScoped<
            IBlobStorageService,
            AzureBlobStorageService>();

        services.AddScoped<
            IFileUploadService,
            FileUploadService>();

        services.AddScoped<IFileManagementService, FileManagementService>();

        return services;
    }
}