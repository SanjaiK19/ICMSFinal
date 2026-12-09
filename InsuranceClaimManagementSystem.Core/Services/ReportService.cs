using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ClaimEntity =
    InsuranceClaimManagement.Models.Claim;

namespace InsuranceClaimManagement.Services
{
    public class ReportService : IReportService
    {
        private const int MaxReportRows = 2000;

        private readonly ApplicationDbContext _context;

        private readonly UserManager<ApplicationUser>
            _userManager;

        public ReportService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }


        // ==========================================
        // 1. Role-specific dashboard
        // ==========================================

        public async Task<ServiceResult<DashboardSummaryDto>>
            GetDashboardAsync(
                ClaimsPrincipal actor,
                CancellationToken ct = default)
        {
            var account = await GetAccountAsync(actor);

            if (account == null)
                return Forbidden<DashboardSummaryDto>();

            var claims = _context.Claims.AsNoTracking();

            // Apply record-level authorization
            // before calculating any statistics.

            if (account.Role == RolesNames.Policyholder)
            {
                claims = claims.Where(c =>
                    c.Policy.PolicyholderId == account.User.Id);
            }
            else if (account.Role == RolesNames.Reviewer)
            {
                claims = claims.Where(c =>
                    c.AssignedReviewerId == account.User.Id &&
                    c.Status != ClaimStatus.Draft &&
                    c.Status != ClaimStatus.Processing);
            }

            // Aggregate claim counts and monetary amounts.

            var groups = await claims
                .GroupBy(c => c.Status)
                .Select(g => new
                {
                    Status = g.Key,

                    Count = g.Count(),

                    Requested = g.Sum(c => c.ClaimAmount),

                    Approved = g.Sum(
                        c => c.ApprovedAmount ?? 0m)
                })
                .ToListAsync(ct);

            var summary = new DashboardSummaryDto
            {
                Role = account.Role,

                FullName = account.User.FullName,

                TotalClaims = groups.Sum(g => g.Count),

                TotalClaimAmount =
                    groups.Sum(g => g.Requested),

                TotalApprovedAmount = groups
                    .Where(g => g.Status == ClaimStatus.Approved)
                    .Sum(g => g.Approved),

                StatusCounts = Enum
                    .GetValues<ClaimStatus>()
                    .Select(status =>
                        new ClaimStatusMetricDto
                        {
                            Status = status.ToString(),

                            Count = groups
                                .FirstOrDefault(g =>
                                    g.Status == status)
                                ?.Count ?? 0
                        })
                    .ToList()
            };

            // Approved amount grouped by policy type.

            summary.ApprovedByPolicyType = await claims
                .Where(c => c.Status == ClaimStatus.Approved)
                .GroupBy(c => c.Policy.PolicyType.Name)
                .Select(g => new PolicyTypeAmountDto
                {
                    PolicyType = g.Key,

                    ApprovedAmount = g.Sum(
                        c => c.ApprovedAmount ?? 0m)
                })
                .OrderByDescending(g => g.ApprovedAmount)
                .ToListAsync(ct);


            // ======================================
            // Administrator-only user statistics
            // ======================================

            if (account.Role == RolesNames.Admin)
            {
                summary.TotalUsers =
                    await _context.Users.CountAsync(ct);

                summary.ActiveUsers =
                    await _context.Users.CountAsync(
                        u => u.IsActive, ct);

                var roleCounts = await
                    (from ur in _context.UserRoles
                     join r in _context.Roles
                        on ur.RoleId equals r.Id
                     group ur by r.Name into g
                     select new
                     {
                         Role = g.Key,

                         Count = g.Count()
                     })
                    .ToListAsync(ct);

                summary.TotalAdministrators = roleCounts
                    .FirstOrDefault(r =>
                        r.Role == RolesNames.Admin)
                    ?.Count ?? 0;

                summary.TotalPolicyholders = roleCounts
                    .FirstOrDefault(r =>
                        r.Role == RolesNames.Policyholder)
                    ?.Count ?? 0;

                summary.TotalReviewers = roleCounts
                    .FirstOrDefault(r =>
                        r.Role == RolesNames.Reviewer)
                    ?.Count ?? 0;
            }


            // ======================================
            // Policy coverage statistics
            // ======================================

            if (account.Role == RolesNames.Admin ||
                account.Role == RolesNames.Policyholder)
            {
                var policies = _context.Policies
                    .AsNoTracking();

                if (account.Role == RolesNames.Policyholder)
                {
                    var today = DateOnly.FromDateTime(
                        DateTime.UtcNow);

                    policies = policies.Where(p =>
                        p.PolicyholderId == account.User.Id &&
                        p.Status == PolicyStatus.Active &&
                        p.StartDate <= today &&
                        p.EndDate >= today);
                }

                summary.TotalPolicies =
                    await policies.CountAsync(ct);

                summary.TotalCoverage =
                    await policies.SumAsync(
                        p => (decimal?)p.CoverageLimit, ct)
                    ?? 0m;

                summary.RemainingCoverage =
                    await policies.SumAsync(
                        p => (decimal?)p.RemainingLimit, ct)
                    ?? 0m;
            }

            return ServiceResult<DashboardSummaryDto>
                .Ok(summary);
        }


        // ==========================================
        // 2. Filterable claim report
        // ==========================================

        public async Task<
            ServiceResult<List<ClaimReportDto>>>
            GetClaimsAsync(
                ClaimReportFilterDto filter,
                ClaimsPrincipal actor,
                CancellationToken ct = default)
        {
            if (!await IsAdminAsync(actor))
                return Forbidden<List<ClaimReportDto>>();

            var error = ServiceValidation.GetError(filter);

            if (error != null)
            {
                return ServiceResult<List<ClaimReportDto>>
                    .Fail(
                        ServiceStatus.ValidationError,
                        error);
            }

            IQueryable<ClaimEntity> query =
                _context.Claims.AsNoTracking();

            // Filter by claim status.

            if (filter.Status.HasValue)
            {
                query = query.Where(c =>
                    c.Status == filter.Status.Value);
            }

            // Filter by policy type.

            if (filter.PolicyTypeId.HasValue)
            {
                query = query.Where(c =>
                    c.Policy.PolicyTypeId ==
                        filter.PolicyTypeId.Value);
            }

            // Filter by UTC creation date.

            if (filter.FromDate.HasValue)
            {
                var from = new DateTimeOffset(
                    filter.FromDate.Value.ToDateTime(
                        TimeOnly.MinValue),
                    TimeSpan.Zero);

                query = query.Where(c =>
                    c.CreatedAt >= from);
            }

            // Use an exclusive upper boundary so that
            // the entire selected To Date is included.

            if (filter.ToDate.HasValue &&
                filter.ToDate.Value != DateOnly.MaxValue)
            {
                var until = new DateTimeOffset(
                    filter.ToDate.Value.AddDays(1)
                        .ToDateTime(TimeOnly.MinValue),
                    TimeSpan.Zero);

                query = query.Where(c =>
                    c.CreatedAt < until);
            }

            var rows = await query
                .OrderByDescending(c => c.CreatedAt)
                .ThenByDescending(c => c.ClaimId)
                .Select(c => new ClaimReportDto
                {
                    ClaimId = c.ClaimId,

                    ClaimReference = c.ClaimReference,

                    PolicyNumber = c.Policy.PolicyNumber,

                    PolicyType = c.Policy.PolicyType.Name,

                    PolicyholderName =
                        c.Policy.Policyholder.FullName,

                    IncidentDate = c.IncidentDate,

                    CreatedAt = c.CreatedAt,

                    SubmittedAt = c.SubmittedAt,

                    ClaimAmount = c.ClaimAmount,

                    ApprovedAmount = c.ApprovedAmount,

                    Status = c.Status
                })
                .Take(MaxReportRows + 1)
                .ToListAsync(ct);

            if (rows.Count > MaxReportRows)
            {
                return ServiceResult<List<ClaimReportDto>>
                    .Fail(
                        ServiceStatus.ValidationError,
                        "The report exceeds 2,000 records. " +
                        "Select a narrower date range or " +
                        "additional filters.");
            }

            return ServiceResult<List<ClaimReportDto>>
                .Ok(rows);
        }


        // ==========================================
        // 3. Policy utilization report
        // ==========================================

        public async Task<
            ServiceResult<List<PolicyUtilizationDto>>>
            GetPolicyUtilizationAsync(
                ClaimsPrincipal actor,
                CancellationToken ct = default)
        {
            if (!await IsAdminAsync(actor))
                return Forbidden<List<PolicyUtilizationDto>>();

            var rows = await _context.Policies
                .AsNoTracking()
                .OrderBy(p => p.PolicyNumber)
                .Select(p => new PolicyUtilizationDto
                {
                    PolicyId = p.PolicyId,

                    PolicyNumber = p.PolicyNumber,

                    PolicyType = p.PolicyType.Name,

                    PolicyholderName =
                        p.Policyholder.FullName,

                    CoverageLimit = p.CoverageLimit,

                    RemainingLimit = p.RemainingLimit,

                    Status = p.Status
                })
                .ToListAsync(ct);

            return ServiceResult<List<PolicyUtilizationDto>>
                .Ok(rows);
        }


        // ==========================================
        // 4. Reviewer workload report
        // ==========================================

        public async Task<
            ServiceResult<List<ReviewerWorkloadDto>>>
            GetReviewerWorkloadAsync(
                ClaimsPrincipal actor,
                CancellationToken ct = default)
        {
            if (!await IsAdminAsync(actor))
                return Forbidden<List<ReviewerWorkloadDto>>();

            // Retrieve all users with Reviewer role.

            var reviewers = await
                (from u in _context.Users.AsNoTracking()

                 join ur in _context.UserRoles
                     on u.Id equals ur.UserId

                 join r in _context.Roles
                     on ur.RoleId equals r.Id

                 where r.Name == RolesNames.Reviewer

                 orderby u.FullName

                 select new
                 {
                     u.Id,

                     u.FullName,

                     u.Email,

                     u.IsActive
                 })
                .ToListAsync(ct);

            // Count claims grouped by assigned reviewer
            // and current claim status.

            var groups = await _context.Claims
                .AsNoTracking()
                .Where(c => c.AssignedReviewerId != null)
                .GroupBy(c => new
                {
                    c.AssignedReviewerId,
                    c.Status
                })
                .Select(g => new
                {
                    ReviewerId =
                        g.Key.AssignedReviewerId!,

                    Status = g.Key.Status,

                    Count = g.Count()
                })
                .ToListAsync(ct);

            var lookup = groups.ToLookup(
                g => g.ReviewerId);

            var rows = new List<ReviewerWorkloadDto>();

            foreach (var reviewer in reviewers)
            {
                var assigned = lookup[reviewer.Id]
                    .ToList();

                int Count(ClaimStatus status)
                {
                    return assigned
                        .Where(g => g.Status == status)
                        .Sum(g => g.Count);
                }

                rows.Add(new ReviewerWorkloadDto
                {
                    ReviewerId = reviewer.Id,

                    ReviewerName = reviewer.FullName,

                    Email = reviewer.Email
                        ?? string.Empty,

                    IsActive = reviewer.IsActive,

                    TotalAssigned =
                        assigned.Sum(g => g.Count),

                    UnderReview =
                        Count(ClaimStatus.UnderReview),

                    CorrectionRequired =
                        Count(ClaimStatus.CorrectionRequired),

                    Reviewed =
                        Count(ClaimStatus.Reviewed),

                    Approved =
                        Count(ClaimStatus.Approved),

                    Rejected =
                        Count(ClaimStatus.Rejected)
                });
            }

            return ServiceResult<List<ReviewerWorkloadDto>>
                .Ok(rows);
        }


        // ==========================================
        // 5. Verify actual user and role
        // ==========================================

        private async Task<ReportAccount?> GetAccountAsync(
            ClaimsPrincipal actor)
        {
            if (actor.Identity?.IsAuthenticated != true)
                return null;

            var user = await _userManager.GetUserAsync(actor);

            if (user == null ||
                !user.IsActive ||
                await _userManager.IsLockedOutAsync(user))
            {
                return null;
            }

            var roles = await _userManager.GetRolesAsync(user);

            // Match the role present in the authenticated
            // principal with the actual database role.

            var allowedRoles = new[]
            {
                RolesNames.Admin,
                RolesNames.Policyholder,
                RolesNames.Reviewer
            };

            var role = allowedRoles.FirstOrDefault(r =>
                actor.IsInRole(r) &&
                roles.Contains(r));

            if (role == null)
                return null;

            return new ReportAccount(user, role);
        }

        private async Task<bool> IsAdminAsync(
            ClaimsPrincipal actor)
        {
            var account = await GetAccountAsync(actor);

            return account?.Role == RolesNames.Admin;
        }

        private sealed record ReportAccount(
            ApplicationUser User,
            string Role);

        private static ServiceResult<T> Forbidden<T>()
        {
            return ServiceResult<T>.Fail(
                ServiceStatus.Forbidden,
                "You do not have permission " +
                "to access this report.");
        }
    }
}