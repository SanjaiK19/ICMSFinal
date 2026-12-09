using System.Threading.RateLimiting;
using InsuranceClaimManagement;
using InsuranceClaimManagement.Authorization;
using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment() &&
    !string.Equals(builder.Configuration["Storage:Provider"], "AzureBlob", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Production requires AzureBlob storage.");

// Controllers

builder.Services.AddControllers();

// Shared business and database services

builder.Services.AddClaimSphereServices(
    builder.Configuration);


// Identity user and role management

builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;
        options.SignIn.RequireConfirmedAccount = !builder.Environment.IsDevelopment();
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager();

// JWT authentication

builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme);

builder.Services.AddProjectJwtAuthentication(
    builder.Configuration);

// Authorization

builder.Services.AddAuthorization(options => options.FallbackPolicy =
    new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ClaimSphere Insurance API",
        Version = "v1",
        Description =
            "REST API for Insurance Claim Management System"
    });

    // Include only REST API endpoints in Swagger.

    options.DocInclusionPredicate(
        (documentName, apiDescription) =>
            apiDescription.RelativePath?
                .StartsWith(
                    "api/",
                    StringComparison.OrdinalIgnoreCase)
            == true);

    // Configure JWT Bearer authentication.

    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description =
                "Enter your JWT access token. " +
                "Do not include the Bearer prefix."
        });

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
});

// Error responses

builder.Services.AddProblemDetails();

var app = builder.Build();
if (builder.Configuration.GetValue<bool>("BootstrapAdmin:SeedOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await InsuranceClaimManagement.Data.DbInitializer.SeedAsync(scope.ServiceProvider);
}

app.UseExceptionHandler();

app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "ClaimSphere API v1");

        options.RoutePrefix = "swagger";

        options.DocumentTitle =
            "ClaimSphere API Documentation";
    });
}
app.UseHttpsRedirection();

if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();