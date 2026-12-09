using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using System.Security.Claims;

namespace InsuranceClaimManagement.ApiClients;

public sealed class PolicyServiceApiClient(ApiTransport api) : IPolicyService
{
    public Task<ServiceResult<List<PolicyDto>>> GetAllAsync(ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<List<PolicyDto>>(HttpMethod.Get, "api/policies", null, cancellationToken);

    public Task<ServiceResult<PolicyDto>> GetByIdAsync(int id, ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<PolicyDto>(HttpMethod.Get, $"api/policies/{id}", null, cancellationToken);

    public Task<ServiceResult<PolicyDto>> CreateAsync(CreatePolicyRequestDto request, ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<PolicyDto>(HttpMethod.Post, "api/policies", request, cancellationToken);

    public Task<ServiceResult<PolicyDto>> UpdateAsync(int id, UpdatePolicyRequestDto request, ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<PolicyDto>(HttpMethod.Put, $"api/policies/{id}", request, cancellationToken);

    public Task<ServiceResult<bool>> DeleteAsync(int id, string? rowVersion, ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<bool>(HttpMethod.Delete, ApiTransport.Query($"api/policies/{id}", "rowVersion", rowVersion), null, cancellationToken);
}
