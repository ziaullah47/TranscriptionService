using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TranscriptionService.Web.Interfaces;

namespace TranscriptionService.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TranscriptionController : ControllerBase
    {
        private readonly ITranscriptionService _transcriptionService;
        private readonly IBlobStorageService _blobStorageService;
        private readonly IAudioValidator _audioValidator;

        public TranscriptionController(ITranscriptionService transcriptionService, IBlobStorageService blobStorageService, IAudioValidator audioValidator)
        {
            _transcriptionService = transcriptionService;
            _blobStorageService = blobStorageService;
            _audioValidator = audioValidator;
        }

        /// <summary>
        /// Upload a file to Azure Blob Storage. Returns the blob name if successful.
        /// </summary>
        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadToBlob([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            if (!_audioValidator.IsSupported(file.FileName, file.ContentType))
                return StatusCode(StatusCodes.Status415UnsupportedMediaType, "Only audio files (wav, mp3, m4a, flac, aac, ogg) are supported.");

            using var stream = file.OpenReadStream();
            var blobName = file.FileName;
            // In production, you might want to ensure unique blob names
            await _blobStorageService.UploadFileAsync(stream, blobName);
            return Ok(new { blobName });
        }

        /// <summary>
        /// Transcribe an audio file. Provide either an uploaded file or a blobName (blob storage identifier).
        /// If blobName is provided, the controller will load the file from Azure Blob Storage, transcribe it,
        /// then store the transcription JSON back to blob storage (with .json extension) and return the result.
        /// </summary>
        [HttpPost]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Transcribe([FromForm] IFormFile? file, [FromForm] string? blobName)
        {
            Stream? audioStream = null;
            string fileName = "unknown.wav";

            if (!string.IsNullOrWhiteSpace(blobName))
            {
                // Load from blob storage
                var downloaded = await _blobStorageService.DownloadToStreamAsync(blobName);
                if (downloaded == null) return NotFound($"Blob '{blobName}' not found.");
                // Validate content type if available or fallback to extension
                var contentType = await _blobStorageService.GetContentTypeAsync(blobName);
                if (!_audioValidator.IsSupported(blobName, contentType))
                {
                    return StatusCode(StatusCodes.Status415UnsupportedMediaType, "The specified blob is not a supported audio file.");
                }

                audioStream = downloaded;
                fileName = blobName;
            }
            else if (file != null && file.Length > 0)
            {
                // Use uploaded file directly
                if (!_audioValidator.IsSupported(file.FileName, file.ContentType))
                    return StatusCode(StatusCodes.Status415UnsupportedMediaType, "Only audio files (wav, mp3, m4a, flac, aac, ogg) are supported.");

                audioStream = file.OpenReadStream();
                fileName = file.FileName;
            }
            else
            {
                return BadRequest("Provide either a file upload or a blobName referencing Azure Blob Storage.");
            }

            var result = await _transcriptionService.TranscribeAsync(audioStream, fileName);

            // Store transcription back to blob storage (same name with .json)
            var transcriptBlobName = fileName + ".transcript.json";
            var json = System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            var uri = await _blobStorageService.UploadTextAsync(transcriptBlobName, json);

            return Ok(new { transcript = result, transcriptBlobUri = uri });
        }
    }
}
