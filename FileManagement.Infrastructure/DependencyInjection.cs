using FileManagement.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Azure.Storage.Blobs;

namespace FileManagement.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services,IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            if (!string.IsNullOrEmpty(connectionString))
            {
                services.AddDbContext<FileManagementDbcontext>(options =>
                {
                    options.UseSqlServer(connectionString);
                });
            }

            var blobConnectionString = configuration["AzureStorage:ConnectionString"];
            var blobServiceUri = configuration["AzureStorage:ServiceUri"];
            if (!string.IsNullOrEmpty(blobConnectionString)){
                services.AddSingleton(new BlobServiceClient(blobConnectionString));
            }
            else if(!string.IsNullOrEmpty(blobServiceUri))
            {
                services.AddSingleton(new BlobServiceClient(new Uri(blobServiceUri), new Azure.Identity.DefaultAzureCredential()));
            }
            return services;
        }
    }
}
