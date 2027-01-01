using FileManagement.Domain.Entities;

using FileManagement.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;

namespace FileManagement.Infrastructure.Persistence;

public class FileManagementDbContext : DbContext
{
    public FileManagementDbContext(
        DbContextOptions<FileManagementDbContext> options)
        : base(options)
    {
    }

    public DbSet<FileMetadata> FileMetadata =>
        Set<FileMetadata>();

    public DbSet<UploadSession> UploadSessions =>
        Set<UploadSession>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(
            new FileMetadataConfiguration());

        modelBuilder.ApplyConfiguration(
            new UploadSessionConfiguration());
    }
}