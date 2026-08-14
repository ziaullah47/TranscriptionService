using TranscriptionService.Web.Interfaces;
using TranscriptionService.Web.Interfaces;
using TranscriptionService.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Register transcription service using Azure Speech
builder.Services.AddSingleton<ITranscriptionService, AzureSpeechTranscriptionService>();
// Register Azure Blob Storage service
builder.Services.AddSingleton<IBlobStorageService, AzureBlobStorageService>();
// Register audio validator to restrict uploads to audio files and make validation extendable
builder.Services.AddSingleton<IAudioValidator, AudioValidator>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
