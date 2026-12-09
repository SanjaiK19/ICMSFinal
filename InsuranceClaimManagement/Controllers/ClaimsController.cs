using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using InsuranceClaimManagement.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InsuranceClaimManagement.Controllers
{
    [Authorize(Roles =
    RolesNames.Admin + "," +
    RolesNames.Policyholder + "," +
    RolesNames.Reviewer)]
    [AutoValidateAntiforgeryToken]
    public class ClaimsController : Controller
    {
        private readonly IClaimService _claimService;

        private readonly IPolicyService _policyService;

        public ClaimsController(
            IClaimService claimService,
            IPolicyService policyService)
        {
            _claimService = claimService;
            _policyService = policyService;
        }


        // ==========================================
        // 1. Claim List / Claim History
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken ct)
        {
            var result = await _claimService.GetAllAsync(
                User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            return View(result.Value);
        }


        // ==========================================
        // 2. Claim Details
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Details(
            int id,
            CancellationToken ct)
        {
            var result = await _claimService.GetByIdAsync(
                id, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            return View(result.Value);
        }


        // ==========================================
        // 3. Create Draft - GET
        // ==========================================

        [HttpGet]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> Create(
            int? policyId,
            CancellationToken ct)
        {
            if (!await PopulatePoliciesAsync(ct))
                return Forbid();

            return View(new CreateClaimViewModel
            {
                PolicyId = policyId ?? 0,

                IncidentDate = DateOnly.FromDateTime(
                    DateTime.UtcNow)
            });
        }


        // ==========================================
        // 4. Create Draft - POST
        // ==========================================

        [HttpPost]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> Create(
            CreateClaimViewModel model,
            CancellationToken ct)
        {
            if (ModelState.IsValid)
            {
                var result = await _claimService.CreateAsync(
                    model, User, ct);

                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] =
                        "Draft claim created. " +
                        "Upload your supporting documents.";

                    return RedirectToAction(
                        nameof(Details),
                        new { id = result.Value!.ClaimId });
                }

                if (result.Status == ServiceStatus.Forbidden)
                    return Forbid();

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Unable to create claim.");
            }

            if (!await PopulatePoliciesAsync(ct))
                return Forbid();

            return View(model);
        }


        // ==========================================
        // 5. Edit Draft - GET
        // ==========================================

        [HttpGet]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> Edit(
            int id,
            CancellationToken ct)
        {
            var result = await _claimService.GetByIdAsync(
                id, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            var claim = result.Value!;

            if (claim.Status != nameof(ClaimStatus.Draft))
                return Conflict("Only drafts can be edited.");

            return View(new EditClaimViewModel
            {
                ClaimId = claim.ClaimId,

                PolicyNumber = claim.PolicyNumber,

                ClaimReference = claim.ClaimReference,

                IncidentDate = claim.IncidentDate,

                Description = claim.Description,

                ClaimAmount = claim.ClaimAmount,

                RemainingPolicyLimit =
                    claim.RemainingPolicyLimit,

                RowVersion = claim.RowVersion
            });
        }


        // ==========================================
        // 6. Edit Draft - POST
        // ==========================================

        [HttpPost]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> Edit(
            [FromRoute] int id,
            EditClaimViewModel model,
            CancellationToken ct)
        {
            var existing = await _claimService.GetByIdAsync(
                id, User, ct);

            if (!existing.Succeeded)
                return Failure(existing.Status);

            var claim = existing.Value!;

            if (claim.Status != nameof(ClaimStatus.Draft))
                return Conflict("Only drafts can be edited.");

            model.ClaimId = id;

            model.PolicyNumber = claim.PolicyNumber;

            model.RemainingPolicyLimit =
                claim.RemainingPolicyLimit;

            if (ModelState.IsValid)
            {
                var result = await _claimService.UpdateAsync(
                    id, model, User, ct);

                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] =
                        "Draft updated successfully.";

                    return RedirectToAction(
                        nameof(Details), new { id });
                }

                if (result.Status == ServiceStatus.Forbidden ||
                    result.Status == ServiceStatus.NotFound)
                {
                    return Failure(result.Status);
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Unable to update claim.");
            }

            return View(model);
        }


        // ==========================================
        // 7. Delete Draft - GET
        // ==========================================

        [HttpGet]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> Delete(
            int id,
            CancellationToken ct)
        {
            return await DraftViewAsync(
                id, "Delete", ct);
        }


        // ==========================================
        // 8. Delete Draft - POST
        // ==========================================

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> DeleteConfirmed(
            [FromRoute] int id,
            string? rowVersion,
            CancellationToken ct)
        {
            var result = await _claimService.DeleteAsync(
                id, rowVersion, User, ct);

            if (!result.Succeeded)
            {
                return MutationFailure(
                    id, result.Status, result.Error);
            }

            TempData["SuccessMessage"] =
                "Draft claim deleted successfully.";

            return RedirectToAction(nameof(Index));
        }


        // ==========================================
        // 9. Upload Document
        // ==========================================

        [HttpPost]
        [Authorize(Roles = RolesNames.Policyholder)]
        [RequestSizeLimit(6 * 1024 * 1024)]
        [RequestFormLimits(
            MultipartBodyLengthLimit = 6 * 1024 * 1024)]
        public async Task<IActionResult> UploadDocument(
            [FromRoute] int id,
            IFormFile? file,
            string? rowVersion,
            CancellationToken ct)
        {
            var result = await _claimService
                .UploadDocumentAsync(
                    id, file, rowVersion, User, ct);

            if (!result.Succeeded)
            {
                return MutationFailure(
                    id, result.Status, result.Error);
            }

            TempData["SuccessMessage"] =
                "Supporting document uploaded.";

            return RedirectToAction(
                nameof(Details), new { id });
        }


        // ==========================================
        // 10. Remove Document
        // ==========================================

        [HttpPost]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> RemoveDocument(
            [FromRoute] int id,
            int documentId,
            string? rowVersion,
            CancellationToken ct)
        {
            var result = await _claimService
                .RemoveDocumentAsync(
                    id, documentId, rowVersion, User, ct);

            if (!result.Succeeded)
            {
                return MutationFailure(
                    id, result.Status, result.Error);
            }

            TempData["SuccessMessage"] =
                "Supporting document removed.";

            return RedirectToAction(
                nameof(Details), new { id });
        }


        // ==========================================
        // 11. Authorized Document Download
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> DownloadDocument(
            int id,
            int documentId,
            CancellationToken ct)
        {
            var result = await _claimService
                .DownloadDocumentAsync(
                    id, documentId, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            var file = result.Value!;

            Response.Headers["X-Content-Type-Options"] =
                "nosniff";

            Response.Headers["Cache-Control"] =
                "no-store";

            return File(
                file.Content,
                "application/octet-stream",
                file.FileName);
        }


        // ==========================================
        // 12. Submit Claim - GET
        // ==========================================

        [HttpGet]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> Submit(
            int id,
            CancellationToken ct)
        {
            return await DraftViewAsync(
                id, "Submit", ct);
        }


        // ==========================================
        // 13. Submit Claim - POST
        // ==========================================

        [HttpPost, ActionName("Submit")]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> SubmitConfirmed(
            [FromRoute] int id,
            string? rowVersion,
            CancellationToken ct)
        {
            var result = await _claimService.SubmitAsync(
                id, rowVersion, User, ct);

            if (!result.Succeeded)
            {
                return MutationFailure(
                    id, result.Status, result.Error);
            }

            if (result.Value!.Status ==
                nameof(ClaimStatus.Rejected))
            {
                TempData["ErrorMessage"] =
                    result.Value.DecisionReason ??
                    "Claim validation was rejected.";
            }
            else
            {
                TempData["SuccessMessage"] =
                    "Claim submitted successfully. " +
                    "Awaiting reviewer assignment.";
            }

            return RedirectToAction(
                nameof(Details), new { id });
        }


        // ==========================================
        // 14. Populate Policy Dropdown
        // ==========================================

        private async Task<bool> PopulatePoliciesAsync(
            CancellationToken ct)
        {
            var result = await _policyService.GetAllAsync(
                User, ct);

            if (!result.Succeeded)
                return false;

            ViewData["Policies"] = result.Value!
                .Select(p => new SelectListItem
                {
                    Value = p.PolicyId.ToString(),

                    Text = $"{p.PolicyNumber} - " +
                           $"{p.PolicyType} - " +
                           $"Available: ₹{p.RemainingLimit:N2}"
                })
                .ToList();

            return true;
        }


        // ==========================================
        // 15. Common Helpers
        // ==========================================

        private async Task<IActionResult> DraftViewAsync(int id,string viewName,CancellationToken ct)
        {
            var result = await _claimService.GetByIdAsync(
                id, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            var claim = result.Value!;

            bool permitted =
                claim.Status == nameof(ClaimStatus.Draft) ||
                (viewName == "Submit" &&
                 claim.Status ==
                    nameof(ClaimStatus.CorrectionRequired));

            if (!permitted)
            {
                return Conflict(
                    "The claim status does not allow this operation.");
            }

            return View(viewName, claim);
        }

        private IActionResult MutationFailure(
            int id,
            ServiceStatus status,
            string? error)
        {
            if (status == ServiceStatus.Forbidden ||
                status == ServiceStatus.NotFound)
            {
                return Failure(status);
            }

            TempData["ErrorMessage"] =
                error ?? "The operation could not be completed.";

            return RedirectToAction(
                nameof(Details), new { id });
        }

        private IActionResult Failure(
            ServiceStatus status)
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