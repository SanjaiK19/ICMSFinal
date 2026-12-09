using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using InsuranceClaimManagement.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsuranceClaimManagementSystem.Controllers
{
    [Authorize(Roles = RolesNames.Reviewer)]
    [AutoValidateAntiforgeryToken]
    public class ReviewsController : Controller
    {
        private readonly IClaimService _claims;

        private readonly IReviewService _reviews;

        public ReviewsController(
            IClaimService claims,
            IReviewService reviews)
        {
            _claims = claims;
            _reviews = reviews;
        }

        // GET: Reviews

        [HttpGet]
        [ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Index(
    [FromServices] IReportService reports,
    CancellationToken ct)
        {
            var summaryResult = await reports.GetDashboardAsync(
                User, ct);

            if (!summaryResult.Succeeded)
                return Failure(summaryResult.Status);

            var claimsResult = await _claims.GetAllAsync(
                User, ct);

            if (!claimsResult.Succeeded)
                return Failure(claimsResult.Status);

            var model = new ReviewerDashboardViewModel
            {
                Summary = summaryResult.Value!,

                Claims = claimsResult.Value!
            };

            return View(model);
        }

        // GET: Reviews/Review/1

        [HttpGet]
        public async Task<IActionResult> Review(
            int id,
            CancellationToken ct)
        {
            var result = await _claims.GetByIdAsync(
                id, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            if (result.Value!.Status !=
                nameof(ClaimStatus.UnderReview))
            {
                return Conflict(
                    "This claim is not currently under review.");
            }

            return View(result.Value);
        }

        // POST: Reviews/Review/1

        [HttpPost]
        public async Task<IActionResult> Review(
            [FromRoute] int id,
            ClaimReviewRequestDto request,
            CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = string.Join(
                    " ",
                    ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e =>
                            string.IsNullOrWhiteSpace(e.ErrorMessage)
                                ? "Invalid form value."
                                : e.ErrorMessage));

                return RedirectToAction(
                    "Details", "Claims", new { id });
            }

            var result = await _reviews.ReviewAsync(
                id, request, User, ct);

            if (!result.Succeeded)
            {
                if (result.Status == ServiceStatus.Forbidden ||
                    result.Status == ServiceStatus.NotFound)
                {
                    return Failure(result.Status);
                }

                TempData["ErrorMessage"] = result.Error;
            }
            else
            {
                TempData["SuccessMessage"] =
                    request.Action ==
                        ReviewerAction.RequestCorrection
                    ? "Correction requested successfully."
                    : "Reviewer recommendation submitted.";
            }

            return RedirectToAction(
                "Details", "Claims", new { id });
        }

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