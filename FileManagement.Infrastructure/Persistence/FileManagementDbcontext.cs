using Microsoft.EntityFrameworkCore;

namespace FileManagement.Infrastructure.Persistence
{
    public sealed class FileManagementDbcontext:DbContext
    {
        public FileManagementDbcontext(DbContextOptions<FileManagementDbcontext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
        }
    }
}
