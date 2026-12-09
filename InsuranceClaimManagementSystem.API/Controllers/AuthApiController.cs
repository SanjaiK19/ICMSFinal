using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.DTOs.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace InsuranceClaimManagementSystem.Controllers.Api
{
    [ApiController]
    [Route("api/auth")]
    [Authorize(
        AuthenticationSchemes =
            JwtBearerDefaults.AuthenticationScheme)]
    [Produces("application/json")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AuthApiController : ControllerBase
    {
        // ==========================================
        // GET: api/auth/me
        // ==========================================

        [HttpGet("me")]
        [ProducesResponseType(
            typeof(UserProfileDto),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            StatusCodes.Status401Unauthorized)]
        public IActionResult Me()
        {
            var response = new UserProfileDto
            {
                UserId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier)
                    ?? string.Empty,

                FullName = User.FindFirstValue(
                    "full_name")
                    ?? string.Empty,

                Email = User.FindFirstValue(
                    ClaimTypes.Email)
                    ?? string.Empty,

                Roles = User.FindAll(
                    ClaimTypes.Role)
                    .Select(role => role.Value)
                    .ToList()
            };

            return Ok(response);
        }


        // ==========================================
        // GET: api/auth/admin
        // ==========================================

        [HttpGet("admin")]
        [Authorize(Roles = RolesNames.Admin)]
        public IActionResult Admin()
        {
            return Ok(new
            {
                message = "Administrator access granted",
                role = RolesNames.Admin,
                user = User.Identity?.Name
            });
        }


        // ==========================================
        // GET: api/auth/policyholder
        // ==========================================

        [HttpGet("policyholder")]
        [Authorize(Roles = RolesNames.Policyholder)]
        public IActionResult Policyholder()
        {
            return Ok(new
            {
                message = "Policyholder access granted",
                role = RolesNames.Policyholder,
                user = User.Identity?.Name
            });
        }


        // ==========================================
        // GET: api/auth/reviewer
        // ==========================================

        [HttpGet("reviewer")]
        [Authorize(Roles = RolesNames.Reviewer)]
        public IActionResult Reviewer()
        {
            return Ok(new
            {
                message = "Reviewer access granted",
                role = RolesNames.Reviewer,
                user = User.Identity?.Name
            });
        }
    }
}