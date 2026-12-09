using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using System.Security.Claims;

namespace InsuranceClaimManagement.ApiClients;

public sealed class ReportServiceApiClient(ApiTransport api) : IReportService
{
    public Task<ServiceResult<DashboardSummaryDto>> GetDashboardAsync(ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<DashboardSummaryDto>(HttpMethod.Get, "api/reports/dashboard", null, ct);

    public Task<ServiceResult<List<ClaimReportDto>>> GetClaimsAsync(ClaimReportFilterDto filter, ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<List<ClaimReportDto>>(HttpMethod.Get, ApiTransport.ReportQuery("api/reports/claims", filter), null, ct);

    public Task<ServiceResult<List<PolicyUtilizationDto>>> GetPolicyUtilizationAsync(ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<List<PolicyUtilizationDto>>(HttpMethod.Get, "api/reports/policy-utilization", null, ct);

    public Task<ServiceResult<List<ReviewerWorkloadDto>>> GetReviewerWorkloadAsync(ClaimsPrincipal actor, CancellationToken ct = default)
        => api.SendAsync<List<ReviewerWorkloadDto>>(HttpMethod.Get, "api/reports/reviewer-workload", null, ct);
}
