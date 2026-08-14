using System;
using System.IO;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using TranscriptionService.Web.Interfaces;

namespace TranscriptionService.Web.Services
{
    public class AzureBlobStorageService : IBlobStorageService
    {
        private readonly BlobContainerClient _containerClient;

        public AzureBlobStorageService(IConfiguration configuration)
        {
            var conn = configuration["AzureBlobStorage:ConnectionString"] ?? Environment.GetEnvironmentVariable("AZURE_BLOB_CONNECTION_STRING");
            var container = configuration["AzureBlobStorage:ContainerName"] ?? "transcription-files";
            if (string.IsNullOrEmpty(conn)) throw new ArgumentException("Azure Blob Storage connection string is not configured. Set AzureBlobStorage:ConnectionString or AZURE_BLOB_CONNECTION_STRING.");

            var serviceClient = new BlobServiceClient(conn);
            _containerClient = serviceClient.GetBlobContainerClient(container);
            _containerClient.CreateIfNotExists(PublicAccessType.None);
        }

        public async Task<string> UploadFileAsync(Stream stream, string fileName)
        {
            var blobClient = _containerClient.GetBlobClient(fileName);
            stream.Position = 0;
            await blobClient.UploadAsync(stream, overwrite: true).ConfigureAwait(false);
            return blobClient.Name;
        }

        public async Task<Stream?> DownloadToStreamAsync(string blobName)
        {
            try
            {
                var blobClient = _containerClient.GetBlobClient(blobName);
                var ms = new MemoryStream();
                await blobClient.DownloadToAsync(ms).ConfigureAwait(false);
                ms.Position = 0;
                return ms;
            }
            catch
            {
                return null;
            }
        }

        public async Task<string?> GetContentTypeAsync(string blobName)
        {
            try
            {
                var blobClient = _containerClient.GetBlobClient(blobName);
                var props = await blobClient.GetPropertiesAsync().ConfigureAwait(false);
                return props.Value.ContentType;
            }
            catch
            {
                return null;
            }
        }

        public async Task<string> UploadTextAsync(string blobName, string content, string contentType = "application/json")
        {
            var blobClient = _containerClient.GetBlobClient(blobName);
            using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));
            await blobClient.UploadAsync(ms, new BlobHttpHeaders { ContentType = contentType }).ConfigureAwait(false);
            return blobClient.Uri.ToString();
        }
    }
}
