using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using System.Security.Claims;

namespace InsuranceClaimManagement.Services.Interfaces
{
    public interface IReportService
    {
        Task<ServiceResult<DashboardSummaryDto>>
            GetDashboardAsync(
                ClaimsPrincipal actor,
                CancellationToken ct = default);

        Task<ServiceResult<List<ClaimReportDto>>>
            GetClaimsAsync(
                ClaimReportFilterDto filter,
                ClaimsPrincipal actor,
                CancellationToken ct = default);

        Task<ServiceResult<List<PolicyUtilizationDto>>>
            GetPolicyUtilizationAsync(
                ClaimsPrincipal actor,
                CancellationToken ct = default);

        Task<ServiceResult<List<ReviewerWorkloadDto>>>
            GetReviewerWorkloadAsync(
                ClaimsPrincipal actor,
                CancellationToken ct = default);
    }
}