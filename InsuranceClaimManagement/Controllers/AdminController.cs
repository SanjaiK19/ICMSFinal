using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsuranceClaimManagement.Controllers
{
    [Authorize(Roles = RolesNames.Admin)]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class AdminController : Controller
    {
        private readonly IReportService _reports;

        public AdminController(IReportService reports)
        {
            _reports = reports;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken ct)
        {
            var result = await _reports.GetDashboardAsync(
                User, ct);

            if (!result.Succeeded)
            {
                if (result.Status == ServiceStatus.Forbidden)
                    return Forbid();

                return StatusCode(500);
            }

            return View(result.Value);
        }
    }
}