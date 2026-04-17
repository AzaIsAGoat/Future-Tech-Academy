using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;

namespace FutureTech.Services
{
    public class BlobStorageService
    {
        private readonly BlobContainerClient _containerClient;

        public BlobStorageService(IConfiguration configuration)
        {
            var config = configuration.GetSection("BlobStorage");
            var blobServiceClient = new BlobServiceClient(config["ConnectionString"]);
            _containerClient = blobServiceClient.GetBlobContainerClient(config["ContainerName"]);
            _containerClient.CreateIfNotExists();
        }

        // Upload image and return the blob URL
        public async Task<string> UploadImageAsync(IFormFile file, string studentId)
        {
            // Validate file type
            var allowedTypes = new[] { "image/jpeg", "image/png" };
            if (!allowedTypes.Contains(file.ContentType.ToLower()))
                throw new InvalidOperationException("Only JPEG and PNG files are allowed.");

            // Validate file size (max 5MB)
            if (file.Length > 5 * 1024 * 1024)
                throw new InvalidOperationException("File size must not exceed 5MB.");

            // Create unique filename
            var extension = Path.GetExtension(file.FileName).ToLower();
            var blobName = $"{studentId}{extension}";

            var blobClient = _containerClient.GetBlobClient(blobName);

            using var stream = file.OpenReadStream();

            // Handle overwrite properly
            await blobClient.DeleteIfExistsAsync();

            await blobClient.UploadAsync(stream, new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = file.ContentType
                }
            });

            return blobClient.Uri.ToString();
        }

        // Generate a SAS token URL for secure temporary access
        public string GenerateSasUrl(string blobUrl, int expiryHours = 1)
        {
            if (string.IsNullOrEmpty(blobUrl)) return null;

            // Extract blob name from URL
            var uri = new Uri(blobUrl);
            var blobName = uri.Segments.Last();

            var blobClient = _containerClient.GetBlobClient(blobName);

            // Build SAS token
            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = _containerClient.Name,
                BlobName = blobName,
                Resource = "b",
                ExpiresOn = DateTimeOffset.UtcNow.AddHours(expiryHours)
            };

            sasBuilder.SetPermissions(BlobSasPermissions.Read);

            return blobClient.GenerateSasUri(sasBuilder).ToString();
        }

        // Delete image from blob storage
        public async Task DeleteImageAsync(string blobUrl)
        {
            if (string.IsNullOrEmpty(blobUrl)) return;

            var uri = new Uri(blobUrl);
            var blobName = uri.Segments.Last();

            var blobClient = _containerClient.GetBlobClient(blobName);
            await blobClient.DeleteIfExistsAsync();
        }
    }
}
