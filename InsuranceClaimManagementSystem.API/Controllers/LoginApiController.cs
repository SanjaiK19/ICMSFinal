using Claim = System.Security.Claims.Claim;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using InsuranceClaimManagement.Authorization;
using InsuranceClaimManagement.DTOs.Authentication;
using InsuranceClaimManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

namespace InsuranceClaimManagementSystem.Controllers.Api;

[ApiController]
[Route("api/auth/login")]
[AllowAnonymous]
[EnableRateLimiting("login")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LoginApiController(UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn, JwtSettings jwt) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Login(ApiLoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive || await users.GetTwoFactorEnabledAsync(user)) return Unauthorized();
        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded) return Unauthorized();
        var roles = (await users.GetRolesAsync(user)).Where(JwtAuthenticationExtensions.IsApplicationRole).ToList();
        if (roles.Count == 0) return Unauthorized();
        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(30);
        var claims = new[] { new Claim("uid", user.Id), new Claim("sst", await users.GetSecurityStampAsync(user)),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")) };
        var token = new JwtSecurityToken(jwt.Issuer, jwt.Audience, claims, now.UtcDateTime, expires.UtcDateTime,
            new SigningCredentials(jwt.Key, SecurityAlgorithms.HmacSha256));
        var profile = new UserProfileDto { UserId = user.Id, Email = user.Email ?? "", FullName = user.FullName, Roles = roles };
        return Ok(new ApiLoginResponse(new JwtSecurityTokenHandler().WriteToken(token), expires, profile));
    }
}
