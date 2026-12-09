using Microsoft.AspNetCore.DataProtection;
using InsuranceClaimManagement.ApiClients;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);
var baseUrl = builder.Configuration["ApiSettings:BaseUrl"];
if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var apiUri) || apiUri.Scheme != Uri.UriSchemeHttps ||
    !string.IsNullOrEmpty(apiUri.UserInfo) || !string.IsNullOrEmpty(apiUri.Query) || !string.IsNullOrEmpty(apiUri.Fragment) ||
    !apiUri.AbsolutePath.EndsWith('/'))
    throw new InvalidOperationException("Configure ApiSettings:BaseUrl as an HTTPS URL ending in '/'.");

builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient("InsuranceApi", client =>
{
    client.BaseAddress = apiUri;
    client.Timeout = TimeSpan.FromSeconds(45);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
builder.Services.AddScoped<ApiTransport>();
builder.Services.AddScoped<IClaimService, ClaimServiceApiClient>();
builder.Services.AddScoped<IPolicyService, PolicyServiceApiClient>();
builder.Services.AddScoped<IPolicyTypeService, PolicyTypeServiceApiClient>();
builder.Services.AddScoped<IUserService, UserServiceApiClient>();
builder.Services.AddScoped<IReviewService, ReviewServiceApiClient>();
builder.Services.AddScoped<IReportService, ReportServiceApiClient>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "ClaimSphere.Auth.v2";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = false;
        options.EventsType = typeof(ApiCookieEvents);
    });
builder.Services.AddScoped<ApiCookieEvents>();
builder.Services.AddAuthorization(options => options.FallbackPolicy =
    new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddControllersWithViews();
builder.Services.AddDataProtection().SetApplicationName("ClaimSphere.Mvc");
var app = builder.Build();
app.UseExceptionHandler("/Errors/Unexpected");
app.UseStatusCodePagesWithReExecute("/Errors/Status/{0}");
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() => { context.Response.Headers.CacheControl = "no-store"; return Task.CompletedTask; });
    await next();
});
app.MapControllers();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
