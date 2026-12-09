using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using InsuranceClaimManagement.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InsuranceClaimManagementSystem.Controllers
{
    [Authorize(Roles = RolesNames.Admin)]
    [AutoValidateAntiforgeryToken]
    public class ClaimAdministrationController : Controller
    {
        private readonly IClaimService _claims;

        private readonly IReviewService _reviews;

        private readonly IUserService _users;

        public ClaimAdministrationController(
            IClaimService claims,
            IReviewService reviews,
            IUserService users)
        {
            _claims = claims;
            _reviews = reviews;
            _users = users;
        }

        // GET: ClaimAdministration/Assign/1

        [HttpGet]
        public async Task<IActionResult> Assign(
            int id,
            CancellationToken ct)
        {
            var result = await _claims.GetByIdAsync(
                id, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            var claim = result.Value!;

            if (claim.Status != nameof(ClaimStatus.PendingReview) &&
                claim.Status != nameof(ClaimStatus.UnderReview))
            {
                return Conflict(
                    "This claim cannot currently be assigned.");
            }

            var users = await _users.GetAllAsync(
                User, cancellationToken: ct);

            if (!users.Succeeded)
                return Failure(users.Status);

            var model = new AssignReviewerViewModel
            {
                Claim = claim,

                Reviewers = users.Value!
                    .Where(u =>
                        u.IsActive &&
                        u.Roles.Contains(RolesNames.Reviewer))
                    .OrderBy(u => u.FullName)
                    .Select(u => new SelectListItem
                    {
                        Value = u.Id,

                        Text = $"{u.FullName} ({u.Email})",

                        Selected =
                            u.Id == claim.AssignedReviewerId
                    })
                    .ToList()
            };

            return View(model);
        }

        // POST: ClaimAdministration/Assign/1

        [HttpPost]
        public async Task<IActionResult> Assign(
            [FromRoute] int id,
            AssignReviewerRequestDto request,
            CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return InvalidForm(id);
            }

            var result = await _reviews.AssignReviewerAsync(
                id, request, User, ct);

            return Finish(
                id, result,
                "Reviewer assigned successfully.");
        }

        // GET: ClaimAdministration/Decide/1

        [HttpGet]
        public async Task<IActionResult> Decide(
            int id,
            CancellationToken ct)
        {
            var result = await _claims.GetByIdAsync(
                id, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            if (result.Value!.Status !=
                nameof(ClaimStatus.Reviewed))
            {
                return Conflict(
                    "Only reviewed claims can be finalized.");
            }

            return View(result.Value);
        }

        // POST: ClaimAdministration/Decide/1

        [HttpPost]
        public async Task<IActionResult> Decide(
            [FromRoute] int id,
            ClaimDecisionRequestDto request,
            CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return InvalidForm(id);

            var result = await _reviews.DecideAsync(
                id, request, User, ct);

            return Finish(
                id,
                result,
                request.Approve == true
                    ? "Claim approved successfully."
                    : "Claim rejected successfully.");
        }

        private IActionResult InvalidForm(int id)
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

        private IActionResult Finish(
            int id,
            ServiceResult<bool> result,
            string successMessage)
        {
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = successMessage;
            }
            else
            {
                if (result.Status == ServiceStatus.Forbidden ||
                    result.Status == ServiceStatus.NotFound)
                {
                    return Failure(result.Status);
                }

                TempData["ErrorMessage"] = result.Error;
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