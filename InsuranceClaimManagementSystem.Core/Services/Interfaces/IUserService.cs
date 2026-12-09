using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using System.Security.Claims;

namespace InsuranceClaimManagement.Services.Interfaces
{
    public interface IUserService
    {
        Task<ServiceResult<List<UserDto>>> GetAllAsync(
            ClaimsPrincipal actor,
            string? search = null,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<UserDto>> GetByIdAsync(
            string id,
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<UserDto>> CreateAsync(
            CreateUserRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<UserDto>> UpdateAsync(
            string id,
            UpdateUserRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<UserDto>> SetActiveAsync(
            string id,
            bool isActive,
            ClaimsPrincipal actor,
            CancellationToken cancellationToken = default);
    }
}