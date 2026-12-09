namespace InsuranceClaimManagement.Services.Interfaces
{
    public interface IDocumentStorageService
    {
        Task SaveAsync(
            string key,
            byte[] content,
            CancellationToken cancellationToken = default);

        Task<Stream?> OpenReadAsync(
            string key,
            CancellationToken cancellationToken = default);

        Task<bool> ExistsAsync(
            string key,
            CancellationToken cancellationToken = default);

        Task DeleteIfExistsAsync(
            string key,
            CancellationToken cancellationToken = default);
    }
}