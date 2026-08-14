using System.Collections.Generic;

namespace TranscriptionService.Web.Models
{
    public class TranscriptResult
    {
        /// <summary>
        /// Full concatenated text of all segments.
        /// </summary>
        public string? FullText { get; set; }

        /// <summary>
        /// Individual segments with timestamps.
        /// </summary>
        public List<Segment> Segments { get; set; } = new List<Segment>();
    }
}
