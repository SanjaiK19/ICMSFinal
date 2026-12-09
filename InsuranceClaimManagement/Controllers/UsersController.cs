using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using InsuranceClaimManagement.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsuranceClaimManagementSystem.Controllers
{
    [Authorize(Roles = RolesNames.Admin)]
    [AutoValidateAntiforgeryToken]
    public class UsersController : Controller
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }


        // ==========================================
        // GET: Users
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            CancellationToken cancellationToken)
        {
            var result = await _userService.GetAllAsync(
                User,
                search,
                cancellationToken);

            if (!result.Succeeded)
            {
                return HandleFailure(result.Status);
            }

            ViewData["Search"] = search;

            return View(result.Value);
        }


        // ==========================================
        // GET: Users/Details/id
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Details(
            string id,
            CancellationToken cancellationToken)
        {
            var result = await _userService.GetByIdAsync(
                id,
                User,
                cancellationToken);

            if (!result.Succeeded)
            {
                return HandleFailure(result.Status);
            }

            return View(result.Value);
        }


        // ==========================================
        // GET: Users/Create
        // ==========================================

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CreateUserViewModel());
        }


        // ==========================================
        // POST: Users/Create
        // ==========================================

        [HttpPost]
        public async Task<IActionResult> Create(
            CreateUserViewModel model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                model.Password = string.Empty;
                model.ConfirmPassword = string.Empty;

                return View(model);
            }

            var request = new CreateUserRequestDto
            {
                FullName = model.FullName,

                Email = model.Email,

                Password = model.Password,

                Role = model.Role
            };

            var result = await _userService.CreateAsync(
                request,
                User,
                cancellationToken);

            if (!result.Succeeded)
            {
                if (result.Status == ServiceStatus.Forbidden)
                {
                    return Forbid();
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Unable to create user.");

                model.Password = string.Empty;
                model.ConfirmPassword = string.Empty;

                return View(model);
            }

            TempData["SuccessMessage"] =
                "User account created successfully.";

            return RedirectToAction(nameof(Index));
        }


        // ==========================================
        // GET: Users/Edit/id
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Edit(
            string id,
            CancellationToken cancellationToken)
        {
            var result = await _userService.GetByIdAsync(
                id,
                User,
                cancellationToken);

            if (!result.Succeeded)
            {
                return HandleFailure(result.Status);
            }

            var user = result.Value!;

            if (!user.CanManage)
            {
                return Forbid();
            }

            var model = new EditUserViewModel
            {
                Id = user.Id,

                FullName = user.FullName,

                Email = user.Email,

                Role = string.Join(", ", user.Roles)
            };

            return View(model);
        }


        // ==========================================
        // POST: Users/Edit/id
        // ==========================================

        [HttpPost]
        public async Task<IActionResult> Edit(
            [FromRoute] string id,
            EditUserViewModel model,
            CancellationToken cancellationToken)
        {
            var existing = await _userService.GetByIdAsync(
                id,
                User,
                cancellationToken);

            if (!existing.Succeeded)
            {
                return HandleFailure(existing.Status);
            }

            var user = existing.Value!;

            if (!user.CanManage)
            {
                return Forbid();
            }

            // Restore display-only information.

            model.Id = user.Id;

            model.Email = user.Email;

            model.Role = string.Join(", ", user.Roles);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var request = new UpdateUserRequestDto
            {
                FullName = model.FullName
            };

            var result = await _userService.UpdateAsync(
                id,
                request,
                User,
                cancellationToken);

            if (!result.Succeeded)
            {
                if (result.Status == ServiceStatus.Forbidden ||
                    result.Status == ServiceStatus.NotFound)
                {
                    return HandleFailure(result.Status);
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Unable to update user.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "User details updated successfully.";

            return RedirectToAction(nameof(Index));
        }


        // ==========================================
        // POST: Users/SetStatus/id
        // ==========================================

        [HttpPost]
        public async Task<IActionResult> SetStatus(
            [FromRoute] string id,
            bool? isActive,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || !isActive.HasValue)
            {
                return BadRequest("Account status is required.");
            }

            var result = await _userService.SetActiveAsync(
                id,
                isActive.Value,
                User,
                cancellationToken);

            if (!result.Succeeded)
            {
                if (result.Status == ServiceStatus.Forbidden ||
                    result.Status == ServiceStatus.NotFound)
                {
                    return HandleFailure(result.Status);
                }

                TempData["ErrorMessage"] = result.Error;

                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = isActive.Value
                ? "User account activated successfully."
                : "User account deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }


        // ==========================================
        // Common Failure Handling
        // ==========================================

        private IActionResult HandleFailure(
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