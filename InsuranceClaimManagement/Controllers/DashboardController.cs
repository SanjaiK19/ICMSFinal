using InsuranceClaimManagement.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;

namespace InsuranceClaimManagement.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        // ==========================================
        // Redirect based on user role
        // ==========================================

        [HttpGet]
        public IActionResult Index()
        {
            if (User.IsInRole(RolesNames.Admin))
            {
                return RedirectToAction(nameof(Admin));
            }

            if (User.IsInRole(RolesNames.Policyholder))
            {
                return RedirectToAction(nameof(Policyholder));
            }

            if (User.IsInRole(RolesNames.Reviewer))
            {
                return RedirectToAction(nameof(Reviewer));
            }

            return Forbid();
        }


        // ==========================================
        // Claims Administrator Dashboard
        // ==========================================

        [HttpGet]
        [Authorize(Roles = RolesNames.Admin)]
        public IActionResult Admin()
        {
            return RedirectToAction("Index", "Admin");
        }


        // ==========================================
        // Policyholder Dashboard
        // ==========================================

        [HttpGet]
        [Authorize(Roles = RolesNames.Policyholder)]
        [ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Policyholder(
    [FromServices] IReportService reports,
    CancellationToken ct)
        {
            var result = await reports.GetDashboardAsync(
                User, ct);

            if (!result.Succeeded)
            {
                if (result.Status == ServiceStatus.Forbidden)
                    return Forbid();

                return StatusCode(500);
            }

            return View("Policyholder", result.Value);
        }


        // ==========================================
        // Reviewer Dashboard
        // ==========================================

        [HttpGet]
        [Authorize(Roles = RolesNames.Reviewer)]
        public IActionResult Reviewer()
        {
            return RedirectToAction("Index", "Reviews");
        }
    }
}