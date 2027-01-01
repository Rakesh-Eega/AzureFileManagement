using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUploadSessionConcurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UploadSessions_ExpiresAt",
                table: "UploadSessions");

            migrationBuilder.DropIndex(
                name: "IX_UploadSessions_OwnerId",
                table: "UploadSessions");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "UploadSessions",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "IX_UploadSessions_OwnerId_ExpiresAt",
                table: "UploadSessions",
                columns: new[] { "OwnerId", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FileMetadata_OwnerId_CreatedAt",
                table: "FileMetadata",
                columns: new[] { "OwnerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FileMetadata_OwnerId_Status_CreatedAt",
                table: "FileMetadata",
                columns: new[] { "OwnerId", "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UploadSessions_OwnerId_ExpiresAt",
                table: "UploadSessions");

            migrationBuilder.DropIndex(
                name: "IX_FileMetadata_OwnerId_CreatedAt",
                table: "FileMetadata");

            migrationBuilder.DropIndex(
                name: "IX_FileMetadata_OwnerId_Status_CreatedAt",
                table: "FileMetadata");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "UploadSessions");

            migrationBuilder.CreateIndex(
                name: "IX_UploadSessions_ExpiresAt",
                table: "UploadSessions",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_UploadSessions_OwnerId",
                table: "UploadSessions",
                column: "OwnerId");
        }
    }
}
