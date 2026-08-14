using System.IO;
using System.Threading.Tasks;

namespace TranscriptionService.Web.Interfaces
{
    public interface IBlobStorageService
    {
        Task<string> UploadFileAsync(Stream stream, string fileName);
        Task<Stream?> DownloadToStreamAsync(string blobName);
        /// <summary>
        /// Get the content type for a blob if available (e.g., "audio/mpeg").
        /// Returns null if the blob does not exist or content type is not set.
        /// </summary>
        Task<string?> GetContentTypeAsync(string blobName);
        Task<string> UploadTextAsync(string blobName, string content, string contentType = "application/json");
    }
}
