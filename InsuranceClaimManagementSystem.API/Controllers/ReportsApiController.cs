using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Extensions;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsuranceClaimManagement.Controllers.Api
{
    [ApiController]
    [Route("api/reports")]
    [Authorize(
        AuthenticationSchemes =
            JwtBearerDefaults.AuthenticationScheme)]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class ReportsApiController : ControllerBase
    {
        private readonly IReportService _reports;

        public ReportsApiController(
            IReportService reports)
        {
            _reports = reports;
        }


        // GET: api/reports/dashboard

        [HttpGet("dashboard")]
        [Authorize(Roles =
            RolesNames.Admin + "," +
            RolesNames.Policyholder + "," +
            RolesNames.Reviewer)]
        public async Task<IActionResult> Dashboard(
            CancellationToken ct)
        {
            var result = await _reports.GetDashboardAsync(
                User, ct);

            return this.ToApiResult(result);
        }


        // GET: api/reports/claims

        [HttpGet("claims")]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> Claims(
            [FromQuery] ClaimReportFilterDto filter,
            CancellationToken ct)
        {
            var result = await _reports.GetClaimsAsync(
                filter, User, ct);

            return this.ToApiResult(result);
        }


        // GET: api/reports/policy-utilization

        [HttpGet("policy-utilization")]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> PolicyUtilization(
            CancellationToken ct)
        {
            var result = await _reports
                .GetPolicyUtilizationAsync(User, ct);

            return this.ToApiResult(result);
        }


        // GET: api/reports/reviewer-workload

        [HttpGet("reviewer-workload")]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> ReviewerWorkload(
            CancellationToken ct)
        {
            var result = await _reports
                .GetReviewerWorkloadAsync(User, ct);

            return this.ToApiResult(result);
        }


        // GET: api/reports/claims/export

        [HttpGet("claims/export")]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> ExportClaims(
            [FromQuery] ClaimReportFilterDto filter,
            CancellationToken ct)
        {
            var result = await _reports.GetClaimsAsync(
                filter, User, ct);

            if (!result.Succeeded)
                return this.ToApiResult(result);

            var content =
                ReportCsvExporter.ExportClaims(result.Value!);

            return File(
                content,
                "text/csv; charset=utf-8",
                $"ClaimSphere-Claims-{DateTime.UtcNow:yyyyMMdd}.csv");
        }
    }
}