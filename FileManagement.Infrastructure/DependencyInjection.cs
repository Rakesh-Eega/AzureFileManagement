using Azure.Core;
using Azure.Identity;
using Azure.Storage.Blobs;
using FileManagement.Application.Interfaces;
using FileManagement.Infrastructure.AzureStorage;
using FileManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FileManagement.Infrastructure;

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

        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<FileManagementDbcontext>(
                options => options.UseSqlServer(connectionString));
        }

        // Azure Storage configuration
        services.Configure<AzureStorageOptions>(configuration.GetSection(AzureStorageOptions.SectionName));

        var storageUri =
            configuration["AzureStorage:ServiceUri"];

        if (!Uri.TryCreate(
                storageUri,
                UriKind.Absolute,
                out var serviceUri) ||
            serviceUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "A valid HTTPS Azure Storage ServiceUri is required.");
        }
        TokenCredential credential = environment.IsDevelopment()
    ? new AzureCliCredential(new AzureCliCredentialOptions
    {
        ProcessTimeout = TimeSpan.FromSeconds(60)
    })
    : new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned);
        // Azure Blob Storage client
        services.AddSingleton(
            _ => new BlobServiceClient(
                serviceUri,
                credential));

        // Storage service
        services.AddScoped<
            IBlobStorageService,
            AzureBlobStorageService>();

        return services;
    }
}
