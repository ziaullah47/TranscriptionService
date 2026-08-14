using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TranscriptionService.Web.Models;

namespace TranscriptionService.Web.Interfaces
{
    public interface ITranscriptionService
    {
        /// <summary>
        /// Transcribe the provided audio stream and return a transcript with timestamps.
        /// </summary>
        Task<TranscriptResult> TranscribeAsync(Stream audioStream, string fileName, CancellationToken cancellationToken = default);
    }
}
