using Claim = System.Security.Claims.Claim;
using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using AppUser = InsuranceClaimManagement.Models.ApplicationUser;

namespace InsuranceClaimManagement.Authorization;

public sealed record JwtSettings(string Issuer, string Audience, SymmetricSecurityKey Key)
{
    public static JwtSettings Load(IConfiguration configuration)
    {
        var issuer = configuration["Jwt:Issuer"];
        var audience = configuration["Jwt:Audience"];
        var encoded = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience) || string.IsNullOrWhiteSpace(encoded))
            throw new InvalidOperationException("Configure Jwt:Issuer, Jwt:Audience and Jwt:SigningKey (base64, >=32 random bytes).");
        var key = Convert.FromBase64String(encoded);
        if (key.Length < 32) throw new InvalidOperationException("JWT signing key must have at least 32 random bytes.");
        return new JwtSettings(issuer, audience, new SymmetricSecurityKey(key));
    }
}
public static class JwtAuthenticationExtensions
{
    public static bool IsApplicationRole(string role) => role is RolesNames.Admin or RolesNames.Policyholder or RolesNames.Reviewer;

    public static IServiceCollection AddProjectJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = JwtSettings.Load(configuration);
        services.AddSingleton(settings);
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.RequireHttpsMetadata = true;
            options.SaveToken = false;
            options.IncludeErrorDetails = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidIssuer = settings.Issuer,
                ValidateAudience = true, ValidAudience = settings.Audience,
                ValidateLifetime = true, RequireExpirationTime = true,
                ValidateIssuerSigningKey = true, RequireSignedTokens = true, IssuerSigningKey = settings.Key,
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }, ClockSkew = TimeSpan.FromSeconds(15)
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    var id = context.Principal?.FindFirst("uid")?.Value;
                    var stamp = context.Principal?.FindFirst("sst")?.Value;
                    if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(stamp)) { context.Fail("Invalid account identity."); return; }
                    var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
                    var user = await users.FindByIdAsync(id);
                    if (user is null || !user.IsActive || await users.IsLockedOutAsync(user) ||
                        stamp != await users.GetSecurityStampAsync(user) ||
                        (!context.HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment() && !user.EmailConfirmed))
                    { context.Fail("Account unavailable."); return; }
                    var roles = (await users.GetRolesAsync(user)).Where(IsApplicationRole).ToList();
                    if (roles.Count == 0) { context.Fail("No application role."); return; }
                    var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.Id),
                        new(ClaimTypes.Name, user.UserName ?? ""), new(ClaimTypes.Email, user.Email ?? ""), new("full_name", user.FullName) };
                    claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
                    context.Principal = new ClaimsPrincipal(new ClaimsIdentity(claims, JwtBearerDefaults.AuthenticationScheme));
                }
            };
        });
        return services;
    }
}
