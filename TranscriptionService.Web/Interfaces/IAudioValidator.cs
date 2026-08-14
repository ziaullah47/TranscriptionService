namespace TranscriptionService.Web.Interfaces
{
    public interface IAudioValidator
    {
        /// <summary>
        /// Returns true if the provided file name or content type represents a supported audio file.
        /// </summary>
        bool IsSupported(string fileName, string? contentType = null);
    }
}
