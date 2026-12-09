using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;

namespace InsuranceClaimManagement.Services
{
    public class PolicyService : IPolicyService
    {
        private readonly ApplicationDbContext _context;

        private readonly UserManager<ApplicationUser>
            _userManager;

        public PolicyService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==========================================
        // 1. Retrieve All Permitted Policies
        // ==========================================

        public async Task<ServiceResult<List<PolicyDto>>>
            GetAllAsync(
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            var query = GetVisiblePolicies(actor);

            if (query == null)
            {
                return ServiceResult<List<PolicyDto>>.Fail(
                    ServiceStatus.Forbidden,
                    "You do not have access to policies.");
            }

            var policies = await ProjectToDto(
                    query.OrderBy(p => p.PolicyNumber))
                .ToListAsync(cancellationToken);

            return ServiceResult<List<PolicyDto>>
                .Ok(policies);
        }

        // ==========================================
        // 2. Retrieve Policy By ID
        // ==========================================

        public async Task<ServiceResult<PolicyDto>>
            GetByIdAsync(
                int id,
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            var query = GetVisiblePolicies(actor);

            if (query == null)
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.Forbidden,
                    "You do not have access to policies.");
            }

            var policy = await ProjectToDto(
                    query.Where(p => p.PolicyId == id))
                .FirstOrDefaultAsync(cancellationToken);

            if (policy == null)
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.NotFound,
                    "Policy not found.");
            }

            return ServiceResult<PolicyDto>.Ok(policy);
        }

        // ==========================================
        // 3. Create Policy
        // ==========================================

        public async Task<ServiceResult<PolicyDto>>
            CreateAsync(
                CreatePolicyRequestDto request,
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            if (!IsAdmin(actor))
            {
                return AdminRequired<PolicyDto>();
            }

            Normalize(request);

            var error = ServiceValidation.GetError(request);

            if (error != null)
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.ValidationError, error);
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            error = await ValidateAssignmentAsync(
                request, null, cancellationToken);

            if (error != null)
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.ValidationError, error);
            }

            bool duplicate = await _context.Policies
                .AnyAsync(
                    p => p.PolicyNumber == request.PolicyNumber,
                    cancellationToken);

            if (duplicate)
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.Conflict,
                    "Policy number already exists.");
            }

            var policy = new Policy
            {
                PolicyNumber = request.PolicyNumber,
                PolicyTypeId = request.PolicyTypeId,
                PolicyholderId = request.PolicyholderId,
                StartDate = request.StartDate!.Value,
                EndDate = request.EndDate!.Value,
                CoverageLimit = request.CoverageLimit,
                RemainingLimit = request.CoverageLimit,
                Status = PolicyStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _context.Policies.Add(policy);

            try
            {
                await _context.SaveChangesAsync(
                    cancellationToken);

                var response = await ReadPolicyAsync(
                    policy.PolicyId, cancellationToken);

                await transaction.CommitAsync(
                    cancellationToken);

                return ServiceResult<PolicyDto>.Ok(response);
            }
            catch (DbUpdateException ex)
                when (IsConstraintConflict(ex))
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.Conflict,
                    "Policy number or related records conflict. " +
                    "Refresh and retry.");
            }
        }

        // ==========================================
        // 4. Update Policy
        // ==========================================

        public async Task<ServiceResult<PolicyDto>>
            UpdateAsync(
                int id,
                UpdatePolicyRequestDto request,
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            if (!IsAdmin(actor))
            {
                return AdminRequired<PolicyDto>();
            }

            Normalize(request);

            var error = ServiceValidation.GetError(request);

            if (error != null)
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.ValidationError, error);
            }

            if (!request.Status.HasValue ||
                !Enum.IsDefined(request.Status.Value))
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.ValidationError,
                    "Invalid policy status.");
            }

            if (!TryReadRowVersion(
                request.RowVersion, out var originalVersion))
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.ValidationError,
                    "Invalid RowVersion.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            var policy = await _context.Policies
                .FirstOrDefaultAsync(
                    p => p.PolicyId == id,
                    cancellationToken);

            if (policy == null)
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.NotFound,
                    "Policy not found.");
            }

            // Reject stale edit requests.

            if (!policy.RowVersion.SequenceEqual(
                originalVersion))
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.Conflict,
                    "This policy has changed. " +
                    "Reload the page before editing again.");
            }

            bool hasClaims = await _context.Claims
                .AnyAsync(
                    c => c.PolicyId == id,
                    cancellationToken);

            decimal utilizedAmount =
                policy.CoverageLimit - policy.RemainingLimit;

            // Protect historical policy information.

            if (hasClaims || utilizedAmount > 0)
            {
                bool protectedFieldsChanged =
                    policy.PolicyNumber != request.PolicyNumber ||
                    policy.PolicyTypeId != request.PolicyTypeId ||
                    policy.PolicyholderId != request.PolicyholderId ||
                    policy.StartDate != request.StartDate!.Value ||
                    policy.EndDate != request.EndDate!.Value;

                if (protectedFieldsChanged)
                {
                    return ServiceResult<PolicyDto>.Fail(
                        ServiceStatus.Conflict,
                        "Policy number, type, holder and dates " +
                        "cannot change after claims exist " +
                        "or coverage has been utilized.");
                }
            }

            // Coverage cannot be reduced below
            // the amount already utilized.

            if (request.CoverageLimit < utilizedAmount)
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.ValidationError,
                    $"Coverage cannot be below the already " +
                    $"utilized amount of {utilizedAmount:N2}.");
            }

            error = await ValidateAssignmentAsync(
                request, policy, cancellationToken);

            if (error != null)
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.ValidationError, error);
            }

            bool duplicate = await _context.Policies
                .AnyAsync(
                    p => p.PolicyNumber == request.PolicyNumber &&
                         p.PolicyId != id,
                    cancellationToken);

            if (duplicate)
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.Conflict,
                    "Another policy has this policy number.");
            }

            // Apply permitted changes.

            policy.PolicyNumber = request.PolicyNumber;
            policy.PolicyTypeId = request.PolicyTypeId;
            policy.PolicyholderId = request.PolicyholderId;
            policy.StartDate = request.StartDate!.Value;
            policy.EndDate = request.EndDate!.Value;

            policy.CoverageLimit = request.CoverageLimit;

            // Preserve approved/utilized coverage.

            policy.RemainingLimit =
                request.CoverageLimit - utilizedAmount;

            policy.Status = request.Status.Value;
            policy.UpdatedAt = DateTimeOffset.UtcNow;

            // Tell EF Core which original version
            // the administrator actually edited.

            _context.Entry(policy)
                .Property(p => p.RowVersion)
                .OriginalValue = originalVersion;

            try
            {
                await _context.SaveChangesAsync(
                    cancellationToken);

                var response = await ReadPolicyAsync(
                    id, cancellationToken);

                await transaction.CommitAsync(
                    cancellationToken);

                return ServiceResult<PolicyDto>.Ok(response);
            }
            catch (DbUpdateConcurrencyException)
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.Conflict,
                    "Another operation changed this policy. " +
                    "Reload and retry.");
            }
            catch (DbUpdateException ex)
                when (IsConstraintConflict(ex))
            {
                return ServiceResult<PolicyDto>.Fail(
                    ServiceStatus.Conflict,
                    "The policy conflicts with existing data. " +
                    "Refresh and retry.");
            }
        }

        // ==========================================
        // 5. Delete Policy
        // ==========================================

        public async Task<ServiceResult<bool>>
            DeleteAsync(
                int id,
                string? rowVersion,
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            if (!IsAdmin(actor))
            {
                return AdminRequired<bool>();
            }

            if (!TryReadRowVersion(
                rowVersion, out var originalVersion))
            {
                return ServiceResult<bool>.Fail(
                    ServiceStatus.ValidationError,
                    "A valid RowVersion is required.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            var policy = await _context.Policies
                .FirstOrDefaultAsync(
                    p => p.PolicyId == id,
                    cancellationToken);

            if (policy == null)
            {
                return ServiceResult<bool>.Fail(
                    ServiceStatus.NotFound,
                    "Policy not found.");
            }

            if (!policy.RowVersion.SequenceEqual(
                originalVersion))
            {
                return ServiceResult<bool>.Fail(
                    ServiceStatus.Conflict,
                    "This policy has changed. Reload and retry.");
            }

            bool hasClaims = await _context.Claims
                .AnyAsync(
                    c => c.PolicyId == id,
                    cancellationToken);

            if (hasClaims ||
                policy.CoverageLimit != policy.RemainingLimit)
            {
                return ServiceResult<bool>.Fail(
                    ServiceStatus.Conflict,
                    "Policies with claim history or utilized " +
                    "coverage cannot be deleted. " +
                    "Deactivate the policy instead.");
            }

            _context.Entry(policy)
                .Property(p => p.RowVersion)
                .OriginalValue = originalVersion;

            _context.Policies.Remove(policy);

            try
            {
                await _context.SaveChangesAsync(
                    cancellationToken);

                await transaction.CommitAsync(
                    cancellationToken);

                return ServiceResult<bool>.Ok(true);
            }
            catch (DbUpdateConcurrencyException)
            {
                return ServiceResult<bool>.Fail(
                    ServiceStatus.Conflict,
                    "The policy changed or was deleted.");
            }
            catch (DbUpdateException ex)
                when (IsConstraintConflict(ex))
            {
                return ServiceResult<bool>.Fail(
                    ServiceStatus.Conflict,
                    "The policy is referenced by other records " +
                    "or another operation is in progress.");
            }
        }

        // ==========================================
        // 6. Validate Policy Assignment
        // ==========================================

        private async Task<string?> ValidateAssignmentAsync(
            CreatePolicyRequestDto request,
            Policy? existingPolicy,
            CancellationToken cancellationToken)
        {
            // Require active policy types when creating
            // or changing the policy type.

            if (existingPolicy == null ||
                existingPolicy.PolicyTypeId != request.PolicyTypeId)
            {
                bool validType = await _context.PolicyTypes
                    .AnyAsync(
                        p => p.PolicyTypeId == request.PolicyTypeId &&
                             p.IsActive,
                        cancellationToken);

                if (!validType)
                {
                    return "Select an existing active policy type.";
                }
            }

            // Require active policyholder accounts when
            // creating or changing the policy assignment.

            if (existingPolicy == null ||
                existingPolicy.PolicyholderId !=
                    request.PolicyholderId)
            {
                var holder = await _userManager.FindByIdAsync(
                    request.PolicyholderId);

                if (holder == null ||
                    !holder.IsActive ||
                    !await _userManager.IsInRoleAsync(
                        holder, RolesNames.Policyholder))
                {
                    return "Select an existing active policyholder.";
                }
            }

            return null;
        }

        // ==========================================
        // 7. Record Ownership Authorization
        // ==========================================

        private IQueryable<Policy>? GetVisiblePolicies(
            ClaimsPrincipal actor)
        {
            if (actor.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            var query = _context.Policies.AsNoTracking();

            if (actor.IsInRole(RolesNames.Admin))
            {
                return query;
            }

            if (actor.IsInRole(RolesNames.Policyholder))
            {
                var userId = actor.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (string.IsNullOrWhiteSpace(userId))
                {
                    return null;
                }

                var today = DateOnly.FromDateTime(
                    DateTime.UtcNow);

                return query.Where(p =>
                    p.PolicyholderId == userId &&
                    p.Status == PolicyStatus.Active &&
                    p.StartDate <= today &&
                    p.EndDate >= today);
            }

            return null;
        }

        // ==========================================
        // 8. Map Entity to DTO
        // ==========================================

        private static IQueryable<PolicyDto> ProjectToDto(
            IQueryable<Policy> query)
        {
            return query.Select(p => new PolicyDto
            {
                PolicyId = p.PolicyId,
                PolicyNumber = p.PolicyNumber,
                PolicyTypeId = p.PolicyTypeId,
                PolicyType = p.PolicyType.Name,
                PolicyholderId = p.PolicyholderId,
                PolicyholderName = p.Policyholder.FullName,
                StartDate = p.StartDate,
                EndDate = p.EndDate,
                CoverageLimit = p.CoverageLimit,
                RemainingLimit = p.RemainingLimit,
                Status = p.Status.ToString(),
                RowVersion = p.RowVersion
            });
        }

        private Task<PolicyDto> ReadPolicyAsync(
            int id,
            CancellationToken cancellationToken)
        {
            return ProjectToDto(
                    _context.Policies.AsNoTracking()
                        .Where(p => p.PolicyId == id))
                .SingleAsync(cancellationToken);
        }

        // ==========================================
        // 9. Common Helpers
        // ==========================================

        private static bool IsAdmin(ClaimsPrincipal actor)
        {
            return actor.Identity?.IsAuthenticated == true &&
                   actor.IsInRole(RolesNames.Admin);
        }

        private static ServiceResult<T> AdminRequired<T>()
        {
            return ServiceResult<T>.Fail(
                ServiceStatus.Forbidden,
                "Administrator access is required.");
        }

        private static void Normalize(
            CreatePolicyRequestDto request)
        {
            request.PolicyNumber =
                request.PolicyNumber?.Trim() ?? string.Empty;

            request.PolicyholderId =
                request.PolicyholderId?.Trim() ?? string.Empty;
        }

        private static bool TryReadRowVersion(
            string? value,
            out byte[] bytes)
        {
            bytes = new byte[8];

            return !string.IsNullOrWhiteSpace(value) &&
                   Convert.TryFromBase64String(
                       value, bytes, out int written) &&
                   written == 8;
        }

        private static bool IsConstraintConflict(
            DbUpdateException exception)
        {
            return exception.InnerException is SqlException sql &&
                (sql.Number == 2601 ||
                 sql.Number == 2627 ||
                 sql.Number == 547 ||
                 sql.Number == 1205);
        }
    }
}