
namespace FileManagement.Infrastructure.AzureStorage
{
    public sealed class AzureStorageOptions
    {
        public const string SectionName = "AzureStorage";

        public string ServiceUri { get; set; } = string.Empty;

        public string ContainerName { get; set; } = "files";

        public int SasExpiryMinutes { get; set; } = 15;

        public int DelegationKeyValidityHours { get; set; } = 1;

        public long MaxFileSizeBytes { get; set; }
            = 5L * 1024 * 1024 * 1024;

        public string[] AllowedContentTypes { get; set; } = [];
    }
}
