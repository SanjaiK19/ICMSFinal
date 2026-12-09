using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using System.Security.Claims;

namespace InsuranceClaimManagement.Services.Interfaces
{
    public interface IPolicyTypeService
    {
        Task<ServiceResult<List<PolicyTypeDto>>> GetAllAsync(
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<PolicyTypeDto>> GetByIdAsync(
            int id,
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<PolicyTypeDto>> CreateAsync(
            PolicyTypeRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<PolicyTypeDto>> UpdateAsync(
            int id,
            PolicyTypeRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<bool>> DeleteAsync(
            int id,
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);
    }
}