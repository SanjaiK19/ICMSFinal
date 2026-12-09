using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using System.Security.Claims;

namespace InsuranceClaimManagement.ApiClients;

public sealed class ClaimServiceApiClient(ApiTransport api) : IClaimService
{
    public Task<ServiceResult<List<ClaimDto>>> GetAllAsync(ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<List<ClaimDto>>(HttpMethod.Get, "api/claims", null, ct);

    public Task<ServiceResult<ClaimDto>> GetByIdAsync(int id, ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<ClaimDto>(HttpMethod.Get, $"api/claims/{id}", null, ct);

    public Task<ServiceResult<ClaimDto>> CreateAsync(CreateClaimRequestDto request, ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<ClaimDto>(HttpMethod.Post, "api/claims", request, ct);

    public Task<ServiceResult<ClaimDto>> UpdateAsync(int id, UpdateClaimRequestDto request, ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<ClaimDto>(HttpMethod.Put, $"api/claims/{id}", request, ct);

    public Task<ServiceResult<bool>> DeleteAsync(int id, string? rowVersion, ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<bool>(HttpMethod.Delete, ApiTransport.Query($"api/claims/{id}", "rowVersion", rowVersion), null, ct);

    public Task<ServiceResult<ClaimDto>> UploadDocumentAsync(int id, IFormFile? file, string? rowVersion, ClaimsPrincipal actor, CancellationToken ct = default)
        => api.UploadAsync($"api/claims/{id}/documents", file, rowVersion, ct);

    public Task<ServiceResult<ClaimDto>> RemoveDocumentAsync(int id, int documentId, string? rowVersion, ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<ClaimDto>(HttpMethod.Delete, ApiTransport.Query($"api/claims/{id}/documents/{documentId}", "rowVersion", rowVersion), null, ct);

    public Task<ServiceResult<ClaimFileDownload>> DownloadDocumentAsync(int id, int documentId, ClaimsPrincipal actor, CancellationToken ct = default)
        => api.DownloadAsync($"api/claims/{id}/documents/{documentId}", ct);

    public Task<ServiceResult<ClaimDto>> SubmitAsync(int id, string? rowVersion, ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<ClaimDto>(HttpMethod.Post, $"api/claims/{id}/submit", new ClaimVersionRequestDto { RowVersion = rowVersion ?? string.Empty }, ct);
}
