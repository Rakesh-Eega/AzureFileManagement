using FileManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FileManagement.Infrastructure.Persistence.Configurations;

public class FileMetadataConfiguration
    : IEntityTypeConfiguration<FileMetadata>
{
    public void Configure(
        EntityTypeBuilder<FileMetadata> builder)
    {
        builder.ToTable("FileMetadata");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.BlobName)
            .HasMaxLength(1024)
            .IsRequired();

        builder.Property(x => x.ContentType)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.OwnerId)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.FileSize)
            .IsRequired();

        builder.Property(x => x.ETag)
            .HasMaxLength(200);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.HasIndex(x => x.OwnerId);

        builder.HasIndex(x => x.BlobName)
            .IsUnique();

        builder.HasIndex(x => x.UploadSessionId)
            .IsUnique();
        builder.HasIndex(x => new
        {
            x.OwnerId,
            x.CreatedAt
        });

        builder.HasIndex(x => new
        {
            x.OwnerId,
            x.Status,
            x.CreatedAt
        });

        builder.HasOne(x => x.UploadSession)
            .WithOne(x => x.FileMetadata)
            .HasForeignKey<FileMetadata>(
                x => x.UploadSessionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}