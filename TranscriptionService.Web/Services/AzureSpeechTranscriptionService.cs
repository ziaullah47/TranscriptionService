using System;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using NAudio.Wave;
using TranscriptionService.Web.Interfaces;
using TranscriptionService.Web.Models;

namespace TranscriptionService.Web.Services
{
    public class AzureSpeechTranscriptionService : ITranscriptionService
    {
        private readonly string _subscriptionKey;
        private readonly string _region;
        private readonly int _chunkSizeSeconds;

        public AzureSpeechTranscriptionService(IConfiguration configuration)
        {
            _subscriptionKey = configuration["AzureSpeech:SubscriptionKey"] ?? Environment.GetEnvironmentVariable("AZURE_SPEECH_KEY");
            _region = configuration["AzureSpeech:Region"] ?? Environment.GetEnvironmentVariable("AZURE_SPEECH_REGION");

            if (string.IsNullOrWhiteSpace(_subscriptionKey) || string.IsNullOrWhiteSpace(_region))
            {
                throw new ArgumentException("Azure Speech configuration is missing. Set AzureSpeech:SubscriptionKey and AzureSpeech:Region or corresponding environment variables.");
            }

            // Chunk size in seconds for batching large files. Default to 30 seconds per chunk.
            if (!int.TryParse(configuration["AzureSpeech:ChunkSizeSeconds"], out _chunkSizeSeconds))
            {
                _chunkSizeSeconds = 30;
            }
        }

        public async Task<TranscriptResult> TranscribeAsync(Stream audioStream, string fileName, CancellationToken cancellationToken = default)
        {
            if (audioStream == null) throw new ArgumentNullException(nameof(audioStream));

            // Save input to temp file
            var ext = Path.GetExtension(fileName);
            if (string.IsNullOrWhiteSpace(ext)) ext = ".wav";

            var inputTemp = Path.Combine(Path.GetTempPath(), $"audio_in_{Guid.NewGuid():N}{ext}");
            await using (var outFs = File.Create(inputTemp))
            {
                await audioStream.CopyToAsync(outFs, cancellationToken).ConfigureAwait(false);
            }

            // Ensure WAV format for the Speech SDK
            var wavTemp = inputTemp;
            if (!ext.Equals(".wav", StringComparison.OrdinalIgnoreCase))
            {
                wavTemp = Path.Combine(Path.GetTempPath(), $"audio_conv_{Guid.NewGuid():N}.wav");
                try
                {
                    using var inputReader = new AudioFileReader(inputTemp);
                    WaveFileWriter.CreateWaveFile16(wavTemp, inputReader);
                }
                catch
                {
                    // conversion failed - cleanup and throw
                    try { File.Delete(inputTemp); } catch { }
                    throw new InvalidOperationException("Failed to convert input audio to WAV for transcription.");
                }
            }

            var result = new TranscriptResult();
            var segments = new List<Segment>();
            var sb = new StringBuilder();

            var config = SpeechConfig.FromSubscription(_subscriptionKey, _region);
            // You can set recognition language via configuration, default to en-US
            var language = "en-US";
            try
            {
                var cfgLang = Environment.GetEnvironmentVariable("AZURE_SPEECH_LANGUAGE");
                if (!string.IsNullOrWhiteSpace(cfgLang)) language = cfgLang;
                var cfgLang2 = System.Environment.GetEnvironmentVariable("AzureSpeech:Language");
                if (!string.IsNullOrWhiteSpace(cfgLang2)) language = cfgLang2;
            }
            catch { }
            config.SpeechRecognitionLanguage = language;

            // Batch the WAV file into smaller chunks and run recognition on each chunk.
            // This is more controlled for large files and avoids holding excessive memory.
            using var reader = new WaveFileReader(wavTemp);
            var bytesPerSecond = reader.WaveFormat.AverageBytesPerSecond;
            var bytesPerChunk = (long)bytesPerSecond * Math.Max(1, _chunkSizeSeconds);
            long bytesRemaining = reader.Length;
            long chunkIndex = 0;
            long totalRead = 0;

            while (bytesRemaining > 0 && !cancellationToken.IsCancellationRequested)
            {
                var chunkPath = Path.Combine(Path.GetTempPath(), $"audio_chunk_{Guid.NewGuid():N}.wav");
                var bytesToWrite = Math.Min(bytesPerChunk, bytesRemaining);

                using (var writer = new WaveFileWriter(chunkPath, reader.WaveFormat))
                {
                    var buffer = new byte[8192];
                    long written = 0;
                    while (written < bytesToWrite)
                    {
                        var toRead = (int)Math.Min(buffer.Length, bytesToWrite - written);
                        var read = reader.Read(buffer, 0, toRead);
                        if (read <= 0) break;
                        writer.Write(buffer, 0, read);
                        written += read;
                        totalRead += read;
                    }
                    writer.Flush();
                }

                // Recognize the chunk using RecognizeOnceAsync to keep per-chunk results concise
                try
                {
                    var audioCfg = AudioConfig.FromWavFileInput(chunkPath);
                    using var recognizer = new SpeechRecognizer(config, audioCfg);
                    var recoResult = await recognizer.RecognizeOnceAsync().ConfigureAwait(false);
                    if (recoResult.Reason == ResultReason.RecognizedSpeech)
                    {
                        var text = recoResult.Text ?? string.Empty;
                        // RecognizeOnce typically reports duration for the chunk; start is chunkIndex * chunkSeconds
                        var chunkStartSec = chunkIndex * (double)_chunkSizeSeconds;
                        var durSec = recoResult.Duration.TotalSeconds;
                        var seg = new Segment { Start = Math.Round(chunkStartSec, 3), End = Math.Round(chunkStartSec + durSec, 3), Text = text };
                        segments.Add(seg);
                        if (sb.Length > 0) sb.Append(' ');
                        sb.Append(text);
                    }
                }
                catch
                {
                    // ignore recognition error on a single chunk and continue
                }

                // cleanup chunk file
                try { if (File.Exists(chunkPath)) File.Delete(chunkPath); } catch { }

                bytesRemaining = reader.Length - totalRead;
                chunkIndex++;
            }

            result.FullText = sb.ToString();
            result.Segments = segments;

            // cleanup temp files
            try { if (File.Exists(inputTemp)) File.Delete(inputTemp); } catch { }
            try { if (wavTemp != inputTemp && File.Exists(wavTemp)) File.Delete(wavTemp); } catch { }

            return result;
        }
    }
}
