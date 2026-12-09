using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using System.Security.Claims;

namespace InsuranceClaimManagement.ApiClients;

public sealed class UserServiceApiClient(ApiTransport api) : IUserService
{
    public Task<ServiceResult<List<UserDto>>> GetAllAsync(ClaimsPrincipal actor, string? search = null, CancellationToken cancellationToken = default)
        => api.SendAsync<List<UserDto>>(HttpMethod.Get, ApiTransport.Query("api/users", "search", search), null, cancellationToken);

    public Task<ServiceResult<UserDto>> GetByIdAsync(string id, ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<UserDto>(HttpMethod.Get, $"api/users/{Uri.EscapeDataString(id)}", null, cancellationToken);

    public Task<ServiceResult<UserDto>> CreateAsync(CreateUserRequestDto request, ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<UserDto>(HttpMethod.Post, "api/users", request, cancellationToken);

    public Task<ServiceResult<UserDto>> UpdateAsync(string id, UpdateUserRequestDto request, ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<UserDto>(HttpMethod.Put, $"api/users/{Uri.EscapeDataString(id)}", request, cancellationToken);

    public Task<ServiceResult<UserDto>> SetActiveAsync(string id, bool isActive, ClaimsPrincipal actor, CancellationToken cancellationToken = default)
        => api.SendAsync<UserDto>(HttpMethod.Put, $"api/users/{Uri.EscapeDataString(id)}/status", new UserStatusRequestDto { IsActive = isActive }, cancellationToken);
}
