using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using InsuranceClaimManagement.Services.Interfaces;
using System.Text.RegularExpressions;

namespace InsuranceClaimManagement.Services;

public sealed class AzureBlobDocumentStorageService(BlobContainerClient container, ILogger<AzureBlobDocumentStorageService> logger) : IDocumentStorageService
{
    private BlobClient Blob(string key)
    {
        if (!Regex.IsMatch(key, @"\A(?:evidence/[a-f0-9]{32}\.(?:pdf|jpg|jpeg|png)|requests/[a-f0-9]{32}\.json)\z", RegexOptions.CultureInvariant))
            throw new ArgumentException("Invalid private storage key.", nameof(key));
        return container.GetBlobClient(key);
    }
    public async Task SaveAsync(string key, byte[] content, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream(content, writable: false);
        await Blob(key).UploadAsync(stream, new BlobUploadOptions
        {
            Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All },
            HttpHeaders = new BlobHttpHeaders { ContentType = key.EndsWith(".json", StringComparison.Ordinal) ? "application/json" : "application/octet-stream" }
        }, cancellationToken);
    }
    public async Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        try { return (await Blob(key).DownloadStreamingAsync(cancellationToken: cancellationToken)).Value.Content; }
        catch (RequestFailedException e) when (e.Status == 404) { return null; }
    }
    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
        (await Blob(key).ExistsAsync(cancellationToken)).Value;
    public async Task DeleteIfExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        try { await Blob(key).DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: cancellationToken); }
        catch (RequestFailedException e) { logger.LogWarning(e, "Blob cleanup failed; reconcile orphaned documents."); }
    }
}

public static class DocumentStorageRegistration
{
    public static IServiceCollection AddClaimDocumentStorage(this IServiceCollection services, IConfiguration config)
    {
        var provider = config["Storage:Provider"] ?? "Local";
        if (string.Equals(provider, "Local", StringComparison.OrdinalIgnoreCase))
        {
            services.AddScoped<IDocumentStorageService, LocalDocumentStorageService>();
            return services;
        }
        if (!string.Equals(provider, "AzureBlob", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Unknown Storage:Provider.");
        var container = config["Storage:Container"];
        if (string.IsNullOrWhiteSpace(container)) throw new InvalidOperationException("Storage:Container is required.");
        var connection = config["Storage:ConnectionString"];
        BlobContainerClient client;
        if (!string.IsNullOrWhiteSpace(connection))
            client = new BlobContainerClient(connection, container);
        else
        {
            if (!Uri.TryCreate(config["Storage:ServiceUri"], UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
                throw new InvalidOperationException("Storage:ServiceUri must be the HTTPS Blob service URL.");
            client = new BlobServiceClient(uri, new DefaultAzureCredential()).GetBlobContainerClient(container);
        }
        services.AddSingleton(client);
        services.AddScoped<IDocumentStorageService, AzureBlobDocumentStorageService>();
        return services;
    }
}
