using InsuranceClaimManagement.Services.Interfaces;
using System.Text.RegularExpressions;

namespace InsuranceClaimManagement.Services
{
    public class LocalDocumentStorageService
        : IDocumentStorageService
    {
        private readonly string _root;

        private readonly ILogger<LocalDocumentStorageService>
            _logger;

        public LocalDocumentStorageService(
            ILogger<LocalDocumentStorageService> logger,
            IWebHostEnvironment environment)
        {
            _logger = logger;

            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "Local document storage is for development only.");
            }

            var localAppData = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);

            if (string.IsNullOrWhiteSpace(localAppData))
            {
                throw new InvalidOperationException(
                    "Local application data directory is unavailable.");
            }

            _root = Path.Combine(
                localAppData,
                "ClaimSphere",
                "PrivateDocuments");

            Directory.CreateDirectory(_root);
        }

        // ==========================================
        // Save a private file
        // ==========================================

        public async Task SaveAsync(
            string key,
            byte[] content,
            CancellationToken cancellationToken = default)
        {
            var path = GetPath(key);

            Directory.CreateDirectory(
                Path.GetDirectoryName(path)!);

            await using var stream = new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true);

            await stream.WriteAsync(
                content.AsMemory(),
                cancellationToken);
        }

        // ==========================================
        // Open a private document
        // ==========================================

        public Task<Stream?> OpenReadAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                Stream stream = new FileStream(
                    GetPath(key),
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    bufferSize: 81920,
                    useAsync: true);

                return Task.FromResult<Stream?>(stream);
            }
            catch (FileNotFoundException)
            {
                return Task.FromResult<Stream?>(null);
            }
            catch (DirectoryNotFoundException)
            {
                return Task.FromResult<Stream?>(null);
            }
        }

        public Task<bool> ExistsAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                File.Exists(GetPath(key)));
        }

        // ==========================================
        // Best-effort file cleanup
        // ==========================================

        public Task DeleteIfExistsAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            try
            {
                File.Delete(GetPath(key));
            }
            catch (IOException ex)
            {
                _logger.LogWarning(
                    ex, "Unable to clean up a private file.");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(
                    ex, "Unable to clean up a private file.");
            }

            return Task.CompletedTask;
        }

        // ==========================================
        // Prevent unsafe storage paths
        // ==========================================

        private string GetPath(string key)
        {
            const string pattern =
                @"\A(?:evidence/[a-f0-9]{32}\.(?:pdf|jpg|jpeg|png)" +
                @"|requests/[a-f0-9]{32}\.json)\z";

            if (!Regex.IsMatch(
                key,
                pattern,
                RegexOptions.CultureInvariant))
            {
                throw new ArgumentException(
                    "Invalid private storage key.");
            }

            return Path.Combine(
                _root,
                key.Replace(
                    '/',
                    Path.DirectorySeparatorChar));
        }
    }
}