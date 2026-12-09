using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using InsuranceClaimManagement.DTOs.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace InsuranceClaimManagement.ApiClients;

public sealed class ApiCookieEvents(IHttpClientFactory factory) : CookieAuthenticationEvents
{
    public static ClaimsPrincipal CreatePrincipal(UserProfileDto profile)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, profile.UserId),
            new(ClaimTypes.Name, profile.Email), new(ClaimTypes.Email, profile.Email), new("full_name", profile.FullName) };
        claims.AddRange(profile.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var token = context.Properties.GetTokenValue("access_token");
        if (string.IsNullOrEmpty(token)) { context.RejectPrincipal(); return; }
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        HttpResponseMessage response;
        try { response = await factory.CreateClient("InsuranceApi").SendAsync(request, context.HttpContext.RequestAborted); }
        catch (HttpRequestException) { context.RejectPrincipal(); return; }
        catch (OperationCanceledException) when (!context.HttpContext.RequestAborted.IsCancellationRequested) { context.RejectPrincipal(); return; }
        using var disposableResponse = response;
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
            return;
        }
        if (!response.IsSuccessStatusCode) { context.RejectPrincipal(); return; }
        var profile = await response.Content.ReadFromJsonAsync<UserProfileDto>(cancellationToken: context.HttpContext.RequestAborted);
        if (profile is null) { context.RejectPrincipal(); return; }
        context.ReplacePrincipal(CreatePrincipal(profile));
        // Do not extend token lifetime or persist a new cookie on each request.
        context.ShouldRenew = false;
    }
}
