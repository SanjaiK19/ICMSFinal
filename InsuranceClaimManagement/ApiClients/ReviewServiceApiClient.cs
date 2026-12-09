using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using System.Security.Claims;

namespace InsuranceClaimManagement.ApiClients;

public sealed class ReviewServiceApiClient(ApiTransport api) : IReviewService
{
    public Task<ServiceResult<bool>> AssignReviewerAsync(int claimId, AssignReviewerRequestDto request, ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<bool>(HttpMethod.Post, $"api/claim-administration/{claimId}/assign", request, ct);

    public Task<ServiceResult<bool>> ReviewAsync(int claimId, ClaimReviewRequestDto request, ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<bool>(HttpMethod.Post, $"api/reviews/{claimId}", request, ct);

    public Task<ServiceResult<bool>> DecideAsync(int claimId, ClaimDecisionRequestDto request, ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<bool>(HttpMethod.Post, $"api/claim-administration/{claimId}/decision", request, ct);
}
