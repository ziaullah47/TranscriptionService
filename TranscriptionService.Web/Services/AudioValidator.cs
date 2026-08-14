using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Configuration;
using TranscriptionService.Web.Interfaces;

namespace TranscriptionService.Web.Services
{
    public class AudioValidator : IAudioValidator
    {
        private readonly HashSet<string> _allowedExtensions;
        private readonly HashSet<string> _allowedContentTypes;

        public AudioValidator(IConfiguration configuration)
        {
            // Read configuration-driven lists; fall back to sensible defaults
            var extensions = configuration.GetSection("Audio:AllowedExtensions").Get<string[]>()
                             ?? new[] { ".wav", ".mp3", ".m4a", ".flac", ".aac", ".ogg" };
            var contentTypes = configuration.GetSection("Audio:AllowedContentTypes").Get<string[]>()
                               ?? new[] { "audio/*" };

            _allowedExtensions = new HashSet<string>(extensions, StringComparer.OrdinalIgnoreCase);
            _allowedContentTypes = new HashSet<string>(contentTypes, StringComparer.OrdinalIgnoreCase);
        }

        public bool IsSupported(string fileName, string? contentType = null)
        {
            if (!string.IsNullOrEmpty(contentType))
            {
                // Accept wildcard audio/* or exact matches
                if (_allowedContentTypes.Contains("audio/*") && contentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
                    return true;

                if (_allowedContentTypes.Contains(contentType))
                    return true;
            }

            if (!string.IsNullOrEmpty(fileName))
            {
                var ext = Path.GetExtension(fileName);
                if (!string.IsNullOrEmpty(ext) && _allowedExtensions.Contains(ext))
                    return true;
            }

            return false;
        }
    }
}
