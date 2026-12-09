using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InsuranceClaimManagement.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _context;

        private readonly UserManager<ApplicationUser>
            _userManager;

        public UserService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }


        // ==========================================
        // 1. Retrieve All Users and Search
        // ==========================================

        public async Task<ServiceResult<List<UserDto>>>
            GetAllAsync(
                ClaimsPrincipal actor,
                string? search = null,
                CancellationToken cancellationToken = default)
        {
            if (!await IsAdminAsync(actor))
            {
                return Forbidden<List<UserDto>>();
            }

            var query = _context.Users.AsNoTracking();

            search = search?.Trim();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(u =>
                    u.FullName.Contains(search) ||
                    (u.Email != null &&
                     u.Email.Contains(search)));
            }

            var users = await query
                .OrderBy(u => u.FullName)
                .Select(u => new UserDto
                {
                    Id = u.Id,

                    FullName = u.FullName,

                    Email = u.Email ?? string.Empty,

                    IsActive = u.IsActive,

                    CreatedAt = u.CreatedAt
                })
                .ToListAsync(cancellationToken);


            // Retrieve user-role mappings.

            var userRoles = await
                (from ur in _context.UserRoles.AsNoTracking()
                 join r in _context.Roles.AsNoTracking()
                     on ur.RoleId equals r.Id
                 select new
                 {
                     ur.UserId,

                     RoleName = r.Name!
                 })
                .ToListAsync(cancellationToken);

            var roleLookup = userRoles.ToLookup(
                x => x.UserId,
                x => x.RoleName);

            foreach (var user in users)
            {
                user.Roles = roleLookup[user.Id]
                    .OrderBy(r => r)
                    .ToList();
            }

            return ServiceResult<List<UserDto>>.Ok(users);
        }


        // ==========================================
        // 2. Retrieve User By ID
        // ==========================================

        public async Task<ServiceResult<UserDto>>
            GetByIdAsync(
                string id,
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            if (!await IsAdminAsync(actor))
            {
                return Forbidden<UserDto>();
            }

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return ServiceResult<UserDto>.Fail(
                    ServiceStatus.NotFound,
                    "User account not found.");
            }

            return ServiceResult<UserDto>.Ok(
                await MapToDtoAsync(user));
        }


        // ==========================================
        // 3. Create Policyholder or Reviewer
        // ==========================================

        public async Task<ServiceResult<UserDto>>
            CreateAsync(
                CreateUserRequestDto request,
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            if (!await IsAdminAsync(actor))
            {
                return Forbidden<UserDto>();
            }

            // Normalize input.

            request.FullName =
                request.FullName?.Trim() ?? string.Empty;

            request.Email =
                request.Email?.Trim() ?? string.Empty;

            request.Role =
                request.Role?.Trim() ?? string.Empty;

            // Do not trim or otherwise alter passwords.

            var error = ServiceValidation.GetError(request);

            if (error != null)
            {
                return ServiceResult<UserDto>.Fail(
                    ServiceStatus.ValidationError,
                    error);
            }

            // Restrict permitted account roles.

            if (!IsManagedRole(request.Role))
            {
                return ServiceResult<UserDto>.Fail(
                    ServiceStatus.ValidationError,
                    "Only Policyholder and Reviewer accounts " +
                    "can be created.");
            }

            // Prevent duplicate email addresses.

            var existingUser =
                await _userManager.FindByEmailAsync(
                    request.Email);

            if (existingUser != null)
            {
                return ServiceResult<UserDto>.Fail(
                    ServiceStatus.Conflict,
                    "An account with this email already exists.");
            }

            // Create the account and assign its role
            // within the same transaction.

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                var user = new ApplicationUser
                {
                    FullName = request.FullName,

                    UserName = request.Email,

                    Email = request.Email,

                    // Administrator-provisioned training accounts.

                    EmailConfirmed = true,

                    IsActive = true,

                    LockoutEnabled = true,

                    CreatedAt = DateTimeOffset.UtcNow
                };

                var createResult =
                    await _userManager.CreateAsync(
                        user,
                        request.Password);

                if (!createResult.Succeeded)
                {
                    await transaction.RollbackAsync(
                        cancellationToken);

                    _context.ChangeTracker.Clear();

                    return IdentityFailure<UserDto>(
                        createResult);
                }

                var roleResult =
                    await _userManager.AddToRoleAsync(
                        user,
                        request.Role);

                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync(
                        cancellationToken);

                    _context.ChangeTracker.Clear();

                    return IdentityFailure<UserDto>(
                        roleResult);
                }

                var response = await MapToDtoAsync(user);

                await transaction.CommitAsync(
                    cancellationToken);

                return ServiceResult<UserDto>.Ok(response);
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                      (sql.Number == 2601 ||
                       sql.Number == 2627))
            {
                await transaction.RollbackAsync(
                    cancellationToken);

                _context.ChangeTracker.Clear();

                return ServiceResult<UserDto>.Fail(
                    ServiceStatus.Conflict,
                    "An account with this email already exists.");
            }
        }


        // ==========================================
        // 4. Update User Details
        // ==========================================

        public async Task<ServiceResult<UserDto>>
            UpdateAsync(
                string id,
                UpdateUserRequestDto request,
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            if (!await IsAdminAsync(actor))
            {
                return Forbidden<UserDto>();
            }

            request.FullName =
                request.FullName?.Trim() ?? string.Empty;

            var error = ServiceValidation.GetError(request);

            if (error != null)
            {
                return ServiceResult<UserDto>.Fail(
                    ServiceStatus.ValidationError,
                    error);
            }

            var userResult = await GetManagedUserAsync(id);

            if (!userResult.Succeeded)
            {
                return ServiceResult<UserDto>.Fail(
                    userResult.Status,
                    userResult.Error!);
            }

            var user = userResult.Value!;

            user.FullName = request.FullName;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                return IdentityFailure<UserDto>(result);
            }

            return ServiceResult<UserDto>.Ok(
                await MapToDtoAsync(user));
        }


        // ==========================================
        // 5. Activate or Deactivate User
        // ==========================================

        public async Task<ServiceResult<UserDto>>
            SetActiveAsync(
                string id,
                bool isActive,
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            if (!await IsAdminAsync(actor))
            {
                return Forbidden<UserDto>();
            }

            var userResult = await GetManagedUserAsync(id);

            if (!userResult.Succeeded)
            {
                return ServiceResult<UserDto>.Fail(
                    userResult.Status,
                    userResult.Error!);
            }

            var user = userResult.Value!;

            // Repeated requests with the same status
            // should not make unnecessary changes.

            if (user.IsActive == isActive)
            {
                return ServiceResult<UserDto>.Ok(
                    await MapToDtoAsync(user));
            }

            user.IsActive = isActive;

            // Save the updated account status and
            // regenerate the Identity security stamp.

            var result = await _userManager
                .UpdateSecurityStampAsync(user);

            if (!result.Succeeded)
            {
                return IdentityFailure<UserDto>(result);
            }

            return ServiceResult<UserDto>.Ok(
                await MapToDtoAsync(user));
        }


        // ==========================================
        // 6. Verify Administrator Authorization
        // ==========================================

        private async Task<bool> IsAdminAsync(
            ClaimsPrincipal actor)
        {
            if (actor.Identity?.IsAuthenticated != true ||
                !actor.IsInRole(RolesNames.Admin))
            {
                return false;
            }

            // Recheck actual account and role in SQL Server.

            var admin = await _userManager.GetUserAsync(actor);

            return admin != null &&
                   admin.IsActive &&
                   await _userManager.IsInRoleAsync(
                       admin,
                       RolesNames.Admin);
        }


        // ==========================================
        // 7. Validate Target Account
        // ==========================================

        private async Task<ServiceResult<ApplicationUser>>
            GetManagedUserAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return ServiceResult<ApplicationUser>.Fail(
                    ServiceStatus.NotFound,
                    "User account not found.");
            }

            var roles = await _userManager.GetRolesAsync(user);

            // Protect administrators and unexpected
            // multi-role accounts from modification.

            if (roles.Count != 1 ||
                !IsManagedRole(roles[0]))
            {
                return ServiceResult<ApplicationUser>.Fail(
                    ServiceStatus.Forbidden,
                    "This account cannot be modified.");
            }

            return ServiceResult<ApplicationUser>.Ok(user);
        }


        // ==========================================
        // 8. Helper Methods
        // ==========================================

        private static bool IsManagedRole(string role)
        {
            return role == RolesNames.Policyholder ||
                   role == RolesNames.Reviewer;
        }

        private static ServiceResult<T> Forbidden<T>()
        {
            return ServiceResult<T>.Fail(
                ServiceStatus.Forbidden,
                "Administrator access is required.");
        }

        private static ServiceResult<T> IdentityFailure<T>(
            IdentityResult result)
        {
            bool isConflict = result.Errors.Any(e =>
                e.Code == "DuplicateEmail" ||
                e.Code == "DuplicateUserName" ||
                e.Code == "ConcurrencyFailure");

            var message = string.Join(
                " ",
                result.Errors.Select(e => e.Description));

            return ServiceResult<T>.Fail(
                isConflict
                    ? ServiceStatus.Conflict
                    : ServiceStatus.ValidationError,
                message);
        }

        private async Task<UserDto> MapToDtoAsync(
            ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);

            return new UserDto
            {
                Id = user.Id,

                FullName = user.FullName,

                Email = user.Email ?? string.Empty,

                IsActive = user.IsActive,

                CreatedAt = user.CreatedAt,

                Roles = roles.ToList()
            };
        }
    }
}