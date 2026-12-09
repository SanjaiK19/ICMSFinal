using System.Security.Claims;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;

namespace InsuranceClaimManagement.Services.Interfaces
{
    public interface IPolicyService
    {
        Task<ServiceResult<List<PolicyDto>>> GetAllAsync(
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<PolicyDto>> GetByIdAsync(
            int id,
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<PolicyDto>> CreateAsync(
            CreatePolicyRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<PolicyDto>> UpdateAsync(
            int id,
            UpdatePolicyRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<bool>> DeleteAsync(
            int id,
            string? rowVersion,
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);
    }
}