using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using InsuranceClaimManagement.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InsuranceClaimManagementSystem.Controllers
{
    [Authorize(Roles = RolesNames.Admin)]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class ReportsController : Controller
    {
        private readonly IReportService _reports;

        private readonly IPolicyTypeService _policyTypes;

        public ReportsController(
            IReportService reports,
            IPolicyTypeService policyTypes)
        {
            _reports = reports;
            _policyTypes = policyTypes;
        }


        // ==========================================
        // GET: Reports
        // GET: Reports?Status=6&PolicyTypeId=1
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index(
            [FromQuery] ClaimReportFilterDto filter,
            CancellationToken ct)
        {
            var types = await _policyTypes.GetAllAsync(
                User, ct);

            if (!types.Succeeded)
                return Failure(types.Status);

            var model = new ClaimReportViewModel
            {
                Filter = filter,

                PolicyTypes = types.Value!
                    .OrderBy(t => t.Name)
                    .Select(t => new SelectListItem
                    {
                        Value = t.PolicyTypeId.ToString(),

                        Text = t.Name +
                            (t.IsActive ? "" : " (Inactive)"),

                        Selected =
                            filter.PolicyTypeId == t.PolicyTypeId
                    })
                    .ToList()
            };

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _reports.GetClaimsAsync(
                filter, User, ct);

            if (!result.Succeeded)
            {
                if (result.Status !=
                    ServiceStatus.ValidationError)
                {
                    return Failure(result.Status);
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Unable to generate report.");

                return View(model);
            }

            model.Claims = result.Value!;

            return View(model);
        }


        // ==========================================
        // GET: Reports/PolicyUtilization
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> PolicyUtilization(
            CancellationToken ct)
        {
            var result = await _reports
                .GetPolicyUtilizationAsync(User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            return View(result.Value);
        }


        // ==========================================
        // GET: Reports/ReviewerWorkload
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> ReviewerWorkload(
            CancellationToken ct)
        {
            var result = await _reports
                .GetReviewerWorkloadAsync(User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            return View(result.Value);
        }


        // ==========================================
        // GET: Reports/ExportCsv
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> ExportCsv(
            [FromQuery] ClaimReportFilterDto filter,
            CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest("Invalid report filters.");
            }

            var result = await _reports.GetClaimsAsync(
                filter, User, ct);

            if (!result.Succeeded)
            {
                if (result.Status ==
                    ServiceStatus.ValidationError)
                {
                    return BadRequest(result.Error);
                }

                return Failure(result.Status);
            }

            var content =
                ReportCsvExporter.ExportClaims(result.Value!);

            var fileName =
                $"ClaimSphere-Claims-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv";

            return File(
                content,
                "text/csv; charset=utf-8",
                fileName);
        }


        // ==========================================
        // Common result handling
        // ==========================================

        private IActionResult Failure(ServiceStatus status)
        {
            return status switch
            {
                ServiceStatus.Forbidden => Forbid(),

                ServiceStatus.NotFound => NotFound(),

                ServiceStatus.Conflict => Conflict(),

                ServiceStatus.ValidationError => BadRequest(),

                _ => StatusCode(500)
            };
        }
    }
}