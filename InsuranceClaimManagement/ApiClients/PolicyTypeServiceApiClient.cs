using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using System.Security.Claims;

namespace InsuranceClaimManagement.ApiClients;

public sealed class PolicyTypeServiceApiClient(ApiTransport api) : IPolicyTypeService
{
    public Task<ServiceResult<List<PolicyTypeDto>>> GetAllAsync(ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<List<PolicyTypeDto>>(HttpMethod.Get, "api/policytypes", null, cancellationToken);

    public Task<ServiceResult<PolicyTypeDto>> GetByIdAsync(int id, ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<PolicyTypeDto>(HttpMethod.Get, $"api/policytypes/{id}", null, cancellationToken);

    public Task<ServiceResult<PolicyTypeDto>> CreateAsync(PolicyTypeRequestDto request, ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<PolicyTypeDto>(HttpMethod.Post, "api/policytypes", request, cancellationToken);

    public Task<ServiceResult<PolicyTypeDto>> UpdateAsync(int id, PolicyTypeRequestDto request, ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<PolicyTypeDto>(HttpMethod.Put, $"api/policytypes/{id}", request, cancellationToken);

    public Task<ServiceResult<bool>> DeleteAsync(int id, ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<bool>(HttpMethod.Delete, $"api/policytypes/{id}", null, cancellationToken);
}
