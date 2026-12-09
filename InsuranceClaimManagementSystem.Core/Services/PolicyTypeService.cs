using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InsuranceClaimManagement.Services
{
    public class PolicyTypeService : IPolicyTypeService
    {
        private readonly ApplicationDbContext _context;

        public PolicyTypeService(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. Get All Policy Types
        // ==========================================

        public async Task<ServiceResult<List<PolicyTypeDto>>>
            GetAllAsync(
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            if (!IsAdmin(actor))
            {
                return ServiceResult<List<PolicyTypeDto>>.Fail(
                    ServiceStatus.Forbidden,
                    "Administrator access is required.");
            }

            var policyTypes = await _context.PolicyTypes
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .Select(p => new PolicyTypeDto
                {
                    PolicyTypeId = p.PolicyTypeId,
                    Name = p.Name,
                    Description = p.Description,
                    IsActive = p.IsActive
                })
                .ToListAsync(cancellationToken);

            return ServiceResult<List<PolicyTypeDto>>
                .Ok(policyTypes);
        }


        // ==========================================
        // 2. Get Policy Type By ID
        // ==========================================

        public async Task<ServiceResult<PolicyTypeDto>>
            GetByIdAsync(
                int id,
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            if (!IsAdmin(actor))
            {
                return ServiceResult<PolicyTypeDto>.Fail(
                    ServiceStatus.Forbidden,
                    "Administrator access is required.");
            }

            var policyType = await _context.PolicyTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.PolicyTypeId == id,
                    cancellationToken);

            if (policyType == null)
            {
                return ServiceResult<PolicyTypeDto>.Fail(
                    ServiceStatus.NotFound,
                    "Policy type not found.");
            }

            return ServiceResult<PolicyTypeDto>
                .Ok(MapToDto(policyType));
        }


        // ==========================================
        // 3. Create Policy Type
        // ==========================================

        public async Task<ServiceResult<PolicyTypeDto>>
            CreateAsync(
                PolicyTypeRequestDto request,
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            if (!IsAdmin(actor))
            {
                return ServiceResult<PolicyTypeDto>.Fail(
                    ServiceStatus.Forbidden,
                    "Administrator access is required.");
            }

            Normalize(request);

            var error = ServiceValidation.GetError(request);

            if (error != null)
            {
                return ServiceResult<PolicyTypeDto>.Fail(
                    ServiceStatus.ValidationError,
                    error);
            }

            bool exists = await _context.PolicyTypes
                .AnyAsync(
                    p => p.Name == request.Name,
                    cancellationToken);

            if (exists)
            {
                return ServiceResult<PolicyTypeDto>.Fail(
                    ServiceStatus.Conflict,
                    "Policy type name already exists.");
            }

            var policyType = new PolicyType
            {
                Name = request.Name,

                Description = request.Description,

                IsActive = request.IsActive!.Value,

                CreatedAt = DateTimeOffset.UtcNow
            };

            _context.PolicyTypes.Add(policyType);

            try
            {
                await _context.SaveChangesAsync(
                    cancellationToken);
            }
            catch (DbUpdateException ex)
                when (IsUniqueViolation(ex))
            {
                return ServiceResult<PolicyTypeDto>.Fail(
                    ServiceStatus.Conflict,
                    "Policy type name already exists.");
            }

            return ServiceResult<PolicyTypeDto>
                .Ok(MapToDto(policyType));
        }


        // ==========================================
        // 4. Update Policy Type
        // ==========================================

        public async Task<ServiceResult<PolicyTypeDto>>
            UpdateAsync(
                int id,
                PolicyTypeRequestDto request,
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            if (!IsAdmin(actor))
            {
                return ServiceResult<PolicyTypeDto>.Fail(
                    ServiceStatus.Forbidden,
                    "Administrator access is required.");
            }

            Normalize(request);

            var error = ServiceValidation.GetError(request);

            if (error != null)
            {
                return ServiceResult<PolicyTypeDto>.Fail(
                    ServiceStatus.ValidationError,
                    error);
            }

            var policyType = await _context.PolicyTypes
                .FirstOrDefaultAsync(
                    p => p.PolicyTypeId == id,
                    cancellationToken);

            if (policyType == null)
            {
                return ServiceResult<PolicyTypeDto>.Fail(
                    ServiceStatus.NotFound,
                    "Policy type not found.");
            }

            bool duplicate = await _context.PolicyTypes
                .AnyAsync(
                    p => p.Name == request.Name &&
                         p.PolicyTypeId != id,
                    cancellationToken);

            if (duplicate)
            {
                return ServiceResult<PolicyTypeDto>.Fail(
                    ServiceStatus.Conflict,
                    "Another policy type has this name.");
            }

            policyType.Name = request.Name;

            policyType.Description = request.Description;

            policyType.IsActive = request.IsActive!.Value;

            policyType.UpdatedAt = DateTimeOffset.UtcNow;

            try
            {
                await _context.SaveChangesAsync(
                    cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return ServiceResult<PolicyTypeDto>.Fail(
                    ServiceStatus.Conflict,
                    "The record changed or was deleted. Refresh and retry.");
            }
            catch (DbUpdateException ex)
                when (IsUniqueViolation(ex))
            {
                return ServiceResult<PolicyTypeDto>.Fail(
                    ServiceStatus.Conflict,
                    "Policy type name already exists.");
            }

            return ServiceResult<PolicyTypeDto>
                .Ok(MapToDto(policyType));
        }


        // ==========================================
        // 5. Delete Policy Type
        // ==========================================

        public async Task<ServiceResult<bool>>
            DeleteAsync(
                int id,
                ClaimsPrincipal actor,
                CancellationToken cancellationToken = default)
        {
            if (!IsAdmin(actor))
            {
                return ServiceResult<bool>.Fail(
                    ServiceStatus.Forbidden,
                    "Administrator access is required.");
            }

            var policyType = await _context.PolicyTypes
                .FirstOrDefaultAsync(
                    p => p.PolicyTypeId == id,
                    cancellationToken);

            if (policyType == null)
            {
                return ServiceResult<bool>.Fail(
                    ServiceStatus.NotFound,
                    "Policy type not found.");
            }

            bool hasPolicies = await _context.Policies
                .AnyAsync(
                    p => p.PolicyTypeId == id,
                    cancellationToken);

            if (hasPolicies)
            {
                return ServiceResult<bool>.Fail(
                    ServiceStatus.Conflict,
                    "This policy type is in use. " +
                    "Deactivate it instead of deleting it.");
            }

            _context.PolicyTypes.Remove(policyType);

            try
            {
                await _context.SaveChangesAsync(
                    cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return ServiceResult<bool>.Fail(
                    ServiceStatus.Conflict,
                    "The record changed or was deleted.");
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                      sql.Number == 547)
            {
                return ServiceResult<bool>.Fail(
                    ServiceStatus.Conflict,
                    "This policy type is referenced by other records.");
            }

            return ServiceResult<bool>.Ok(true);
        }


        // ==========================================
        // Private Helper Methods
        // ==========================================

        private static bool IsAdmin(ClaimsPrincipal actor)
        {
            return actor.Identity?.IsAuthenticated == true &&
                   actor.IsInRole(RolesNames.Admin);
        }

        private static void Normalize(
            PolicyTypeRequestDto request)
        {
            request.Name =
                request.Name?.Trim() ?? string.Empty;

            request.Description =
                string.IsNullOrWhiteSpace(request.Description)
                    ? null
                    : request.Description.Trim();
        }

        private static bool IsUniqueViolation(
            DbUpdateException exception)
        {
            return exception.InnerException is SqlException sql &&
                   (sql.Number == 2601 || sql.Number == 2627);
        }

        private static PolicyTypeDto MapToDto(
            PolicyType policyType)
        {
            return new PolicyTypeDto
            {
                PolicyTypeId = policyType.PolicyTypeId,

                Name = policyType.Name,

                Description = policyType.Description,

                IsActive = policyType.IsActive
            };
        }
    }
}