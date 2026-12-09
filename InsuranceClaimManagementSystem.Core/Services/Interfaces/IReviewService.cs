using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using System.Security.Claims;

namespace InsuranceClaimManagement.Services.Interfaces
{
    public interface IReviewService
    {
        Task<ServiceResult<bool>> AssignReviewerAsync(
            int claimId,
            AssignReviewerRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken ct = default);

        Task<ServiceResult<bool>> ReviewAsync(
            int claimId,
            ClaimReviewRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken ct = default);

        Task<ServiceResult<bool>> DecideAsync(
            int claimId,
            ClaimDecisionRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken ct = default);
    }
}