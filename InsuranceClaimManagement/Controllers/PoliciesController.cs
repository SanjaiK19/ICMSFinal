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
    [Authorize(Roles =
        RolesNames.Admin + "," + RolesNames.Policyholder)]
    [AutoValidateAntiforgeryToken]
    public class PoliciesController : Controller
    {
        private readonly IPolicyService _policyService;

        private readonly IPolicyTypeService _typeService;

        private readonly IUserService _userService;

        public PoliciesController(
            IPolicyService policyService,
            IPolicyTypeService typeService,
            IUserService userService)
        {
            _policyService = policyService;
            _typeService = typeService;
            _userService = userService;
        }

        // ==========================================
        // 1. Administrator Policy List
        // ==========================================

        [HttpGet]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> Index(
            CancellationToken ct)
        {
            var result = await _policyService.GetAllAsync(
                User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            return View(result.Value);
        }

        // ==========================================
        // 2. Policyholder My Policies
        // ==========================================

        [HttpGet]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> MyPolicies(
            CancellationToken ct)
        {
            var result = await _policyService.GetAllAsync(
                User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            return View(result.Value);
        }

        // ==========================================
        // 3. Policy Details
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Details(
            int id, CancellationToken ct)
        {
            var result = await _policyService.GetByIdAsync(
                id, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            return View(result.Value);
        }

        // ==========================================
        // 4. Create Policy - GET
        // ==========================================

        [HttpGet]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> Create(
            CancellationToken ct)
        {
            if (!await PopulateDropdownsAsync(null, ct))
                return Forbid();

            var today = DateOnly.FromDateTime(
                DateTime.UtcNow);

            return View(new CreatePolicyViewModel
            {
                StartDate = today,
                EndDate = today.AddYears(1).AddDays(-1)
            });
        }

        // ==========================================
        // 5. Create Policy - POST
        // ==========================================

        [HttpPost]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> Create(
            CreatePolicyViewModel model,
            CancellationToken ct)
        {
            if (ModelState.IsValid)
            {
                var result = await _policyService.CreateAsync(
                    model, User, ct);

                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] =
                        "Policy created successfully.";

                    return RedirectToAction(nameof(Index));
                }

                if (result.Status == ServiceStatus.Forbidden)
                    return Forbid();

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Unable to create policy.");
            }

            // Repopulate dropdowns when validation fails.

            if (!await PopulateDropdownsAsync(null, ct))
                return Forbid();

            return View(model);
        }

        // ==========================================
        // 6. Edit Policy - GET
        // ==========================================

        [HttpGet]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> Edit(
            int id, CancellationToken ct)
        {
            var result = await _policyService.GetByIdAsync(
                id, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            var policy = result.Value!;

            if (!await PopulateDropdownsAsync(policy, ct))
                return Forbid();

            return View(new EditPolicyViewModel
            {
                PolicyId = policy.PolicyId,

                PolicyNumber = policy.PolicyNumber,

                PolicyTypeId = policy.PolicyTypeId,

                PolicyholderId = policy.PolicyholderId,

                StartDate = policy.StartDate,

                EndDate = policy.EndDate,

                CoverageLimit = policy.CoverageLimit,

                UtilizedAmount = policy.UtilizedAmount,

                Status = Enum.Parse<PolicyStatus>(
                    policy.Status),

                RowVersion = Convert.ToBase64String(
                    policy.RowVersion)
            });
        }

        // ==========================================
        // 7. Edit Policy - POST
        // ==========================================

        [HttpPost]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> Edit(
            [FromRoute] int id,
            EditPolicyViewModel model,
            CancellationToken ct)
        {
            var existing = await _policyService.GetByIdAsync(
                id, User, ct);

            if (!existing.Succeeded)
                return Failure(existing.Status);

            var policy = existing.Value!;

            model.PolicyId = id;
            model.UtilizedAmount = policy.UtilizedAmount;

            if (ModelState.IsValid)
            {
                var result = await _policyService.UpdateAsync(
                    id, model, User, ct);

                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] =
                        "Policy updated successfully.";

                    return RedirectToAction(nameof(Index));
                }

                if (result.Status == ServiceStatus.Forbidden ||
                    result.Status == ServiceStatus.NotFound)
                {
                    return Failure(result.Status);
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Unable to update policy.");
            }

            // Preserve the original submitted RowVersion.
            // The administrator must reload after a conflict.

            if (!await PopulateDropdownsAsync(policy, ct))
                return Forbid();

            return View(model);
        }

        // ==========================================
        // 8. Delete Policy - GET
        // ==========================================

        [HttpGet]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> Delete(
            int id, CancellationToken ct)
        {
            var result = await _policyService.GetByIdAsync(
                id, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            return View(result.Value);
        }

        // ==========================================
        // 9. Delete Policy - POST
        // ==========================================

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> DeleteConfirmed(
            [FromRoute] int id,
            string? rowVersion,
            CancellationToken ct)
        {
            var result = await _policyService.DeleteAsync(
                id, rowVersion, User, ct);

            if (!result.Succeeded)
            {
                if (result.Status == ServiceStatus.Forbidden ||
                    result.Status == ServiceStatus.NotFound)
                {
                    return Failure(result.Status);
                }

                TempData["ErrorMessage"] = result.Error;

                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] =
                "Policy deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // 10. Populate Dropdown Options
        // ==========================================

        private async Task<bool> PopulateDropdownsAsync(
            PolicyDto? existingPolicy,
            CancellationToken ct)
        {
            var types = await _typeService.GetAllAsync(
                User, ct);

            var users = await _userService.GetAllAsync(
                User, cancellationToken: ct);

            if (!types.Succeeded || !users.Succeeded)
                return false;

            ViewData["PolicyTypes"] = types.Value!
                .Where(t =>
                    t.IsActive ||
                    t.PolicyTypeId == existingPolicy?.PolicyTypeId)
                .OrderBy(t => t.Name)
                .Select(t => new SelectListItem
                {
                    Value = t.PolicyTypeId.ToString(),

                    Text = t.Name +
                        (t.IsActive ? "" : " (Inactive)")
                })
                .ToList();

            ViewData["Policyholders"] = users.Value!
                .Where(u =>
                    (u.IsActive &&
                     u.Roles.Contains(RolesNames.Policyholder)) ||
                    u.Id == existingPolicy?.PolicyholderId)
                .OrderBy(u => u.FullName)
                .Select(u => new SelectListItem
                {
                    Value = u.Id,

                    Text = $"{u.FullName} ({u.Email})" +
                        (u.IsActive ? "" : " - Inactive")
                })
                .ToList();

            return true;
        }

        // ==========================================
        // 11. Common Failure Handling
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