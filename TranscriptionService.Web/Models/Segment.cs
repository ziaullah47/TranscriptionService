namespace TranscriptionService.Web.Models
{
    public class Segment
    {
        /// <summary>
        /// Start time in seconds.
        /// </summary>
        public double Start { get; set; }

        /// <summary>
        /// End time in seconds.
        /// </summary>
        public double End { get; set; }

        /// <summary>
        /// Transcribed text for this segment.
        /// </summary>
        public string? Text { get; set; }
    }
}
