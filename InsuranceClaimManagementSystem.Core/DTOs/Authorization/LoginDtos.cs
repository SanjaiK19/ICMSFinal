using System.ComponentModel.DataAnnotations;
namespace InsuranceClaimManagement.DTOs.Authentication;
public sealed class ApiLoginRequest
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
    [Required, StringLength(256)] public string Password { get; set; } = "";
}
public sealed record ApiLoginResponse(string AccessToken, DateTimeOffset ExpiresAt, UserProfileDto Profile);
