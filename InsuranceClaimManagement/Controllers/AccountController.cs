using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using InsuranceClaimManagement.ApiClients;
using InsuranceClaimManagement.DTOs.Authentication;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;

namespace InsuranceClaimManagement.Controllers
{
    public class AccountController : Controller
    {
        private readonly IHttpClientFactory _factory;
        public AccountController(IHttpClientFactory factory) => _factory = factory;

        // ==========================================
        // GET: Account/Login
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(
                    "Index", "Dashboard");
            }

            var model = new LoginViewModel
            {
                ReturnUrl = returnUrl
            };

            return View(model);
        }


        // ==========================================
        // POST: Account/Login
        // ==========================================

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(
                    "Index", "Dashboard");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            using var response = await _factory.CreateClient("InsuranceApi").PostAsJsonAsync(
                "api/auth/login", new ApiLoginRequest { Email = model.Email.Trim(), Password = model.Password }, HttpContext.RequestAborted);
            if (!response.IsSuccessStatusCode)
            {
                if ((int)response.StatusCode >= 500) response.EnsureSuccessStatusCode();
                ModelState.AddModelError(string.Empty, "Invalid email or password, account unavailable, or too many attempts.");
                return View(model);
            }
            var login = await response.Content.ReadFromJsonAsync<ApiLoginResponse>(cancellationToken: HttpContext.RequestAborted)
                ?? throw new HttpRequestException("API returned an empty login response.");
            var properties = new AuthenticationProperties { IsPersistent = model.RememberMe,
                ExpiresUtc = login.ExpiresAt, AllowRefresh = false };
            properties.StoreTokens(new[] { new AuthenticationToken { Name = "access_token", Value = login.AccessToken } });
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                ApiCookieEvents.CreatePrincipal(login.Profile), properties);

            // 6. Redirect to originally requested local page

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) &&
                Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            // 7. Redirect to role-based dashboard

            return RedirectToAction(
                "Index", "Dashboard");
        }


        // ==========================================
        // POST: Account/Logout
        // ==========================================

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction(nameof(Login));
        }


        // ==========================================
        // GET: Account/AccessDenied
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            Response.StatusCode = 403;

            return View();
        }
    }
}