using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using InsuranceClaimManagement.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsuranceClaimManagement.Controllers
{
    [Authorize(Roles = RolesNames.Admin)]
    [AutoValidateAntiforgeryToken]
    public class PolicyTypesController : Controller
    {
        private readonly IPolicyTypeService _service;

        public PolicyTypesController(
            IPolicyTypeService service)
        {
            _service = service;
        }

        // GET: PolicyTypes

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken ct)
        {
            var result = await _service.GetAllAsync(
                User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            return View(result.Value);
        }

        // GET: PolicyTypes/Details/1

        [HttpGet]
        public async Task<IActionResult> Details(
            int id, CancellationToken ct)
        {
            var result = await _service.GetByIdAsync(
                id, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            return View(result.Value);
        }

        // GET: PolicyTypes/Create

        [HttpGet]
        public IActionResult Create()
        {
            return View(new PolicyTypeViewModel
            {
                IsActive = true
            });
        }

        // POST: PolicyTypes/Create

        [HttpPost]
        public async Task<IActionResult> Create(
            PolicyTypeViewModel model,
            CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _service.CreateAsync(
                model, User, ct);

            if (!result.Succeeded)
            {
                if (result.Status == ServiceStatus.Forbidden)
                    return Forbid();

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Unable to create policy type.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Policy type created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: PolicyTypes/Edit/1

        [HttpGet]
        public async Task<IActionResult> Edit(
            int id, CancellationToken ct)
        {
            var result = await _service.GetByIdAsync(
                id, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            var item = result.Value!;

            return View(new PolicyTypeViewModel
            {
                PolicyTypeId = item.PolicyTypeId,
                Name = item.Name,
                Description = item.Description,
                IsActive = item.IsActive
            });
        }

        // POST: PolicyTypes/Edit/1

        [HttpPost]
        public async Task<IActionResult> Edit(
            [FromRoute] int id,
            PolicyTypeViewModel model,
            CancellationToken ct)
        {
            model.PolicyTypeId = id;

            if (!ModelState.IsValid)
                return View(model);

            var result = await _service.UpdateAsync(
                id, model, User, ct);

            if (!result.Succeeded)
            {
                if (result.Status == ServiceStatus.Forbidden ||
                    result.Status == ServiceStatus.NotFound)
                {
                    return Failure(result.Status);
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Unable to update policy type.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Policy type updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: PolicyTypes/Delete/1

        [HttpGet]
        public async Task<IActionResult> Delete(
            int id, CancellationToken ct)
        {
            var result = await _service.GetByIdAsync(
                id, User, ct);

            if (!result.Succeeded)
                return Failure(result.Status);

            return View(result.Value);
        }

        // POST: PolicyTypes/Delete/1

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(
            [FromRoute] int id,
            CancellationToken ct)
        {
            var result = await _service.DeleteAsync(
                id, User, ct);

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
                "Policy type deleted successfully.";

            return RedirectToAction(nameof(Index));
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