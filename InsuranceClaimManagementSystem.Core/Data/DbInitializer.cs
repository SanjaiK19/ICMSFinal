using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.Models;
using Microsoft.AspNetCore.Identity;

namespace InsuranceClaimManagement.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(
            IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = serviceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var configuration = serviceProvider
                .GetRequiredService<IConfiguration>();

            var environment = serviceProvider
                .GetRequiredService<IWebHostEnvironment>();

            var context = serviceProvider
                .GetRequiredService<ApplicationDbContext>();

            // 1. Create application roles

            string[] roles =
            {
                RolesNames.Admin,
                RolesNames.Policyholder,
                RolesNames.Reviewer
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    EnsureSucceeded(result, "Create role");
                }
            }

            // 2. Read administrator configuration

            var adminEmail =
                configuration["BootstrapAdmin:Email"]?.Trim();

            var adminPassword =
                configuration["BootstrapAdmin:Password"];

            // 3. Create initial administrator

            if (!string.IsNullOrWhiteSpace(adminEmail))
            {
                await EnsureUserAsync(
                    userManager,
                    context,
                    adminEmail,
                    adminPassword,
                    "System Administrator",
                    RolesNames.Admin);
            }
            else
            {
                // Allow startup without bootstrap credentials
                // if an active administrator already exists.

                var admins = await userManager
                    .GetUsersInRoleAsync(RolesNames.Admin);

                if (!admins.Any(u => u.IsActive))
                {
                    throw new InvalidOperationException(
                        "Configure BootstrapAdmin credentials " +
                        "before starting the application.");
                }
            }

            // 4. Development-only test accounts

            if (environment.IsDevelopment())
            {
                var policyholderPassword = configuration[
                    "DevelopmentUsers:PolicyholderPassword"];

                var reviewerPassword = configuration[
                    "DevelopmentUsers:ReviewerPassword"];

                if (!string.IsNullOrWhiteSpace(
                    policyholderPassword))
                {
                    await EnsureUserAsync(
                        userManager,
                        context,
                        "policyholder@claimsphere.example",
                        policyholderPassword,
                        "Demo Policyholder",
                        RolesNames.Policyholder);
                }

                if (!string.IsNullOrWhiteSpace(
                    reviewerPassword))
                {
                    await EnsureUserAsync(
                        userManager,
                        context,
                        "reviewer@claimsphere.example",
                        reviewerPassword,
                        "Demo Reviewer",
                        RolesNames.Reviewer);
                }
            }
        }


        // Create a user only if the account does not exist.

        private static async Task EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            string email,
            string? password,
            string fullName,
            string role)
        {
            var existingUser =
                await userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                // Do not automatically grant privileges
                // to an unrelated existing account.

                if (!existingUser.IsActive ||
                    !await userManager.IsInRoleAsync(
                        existingUser, role))
                {
                    throw new InvalidOperationException(
                        $"Existing account is inactive or " +
                        $"does not have the expected role: {role}");
                }

                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    $"A password is required to create the {role} user.");
            }

            // User creation and role assignment must
            // either both succeed or both fail.

            await using var transaction =
                await context.Database.BeginTransactionAsync();

            var user = new ApplicationUser
            {
                FullName = fullName,
                UserName = email,
                Email = email,

                // These are operator-provisioned accounts.
                EmailConfirmed = true,

                IsActive = true,
                LockoutEnabled = true,
                CreatedAt = DateTimeOffset.UtcNow
            };

            var createResult =
                await userManager.CreateAsync(user, password);

            EnsureSucceeded(createResult, "Create user");

            var roleResult =
                await userManager.AddToRoleAsync(user, role);

            EnsureSucceeded(roleResult, "Assign role");

            await transaction.CommitAsync();
        }


        // Handle Identity operation failures.

        private static void EnsureSucceeded(
            IdentityResult result,
            string operation)
        {
            if (!result.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    result.Errors.Select(e => e.Description));

                throw new InvalidOperationException(
                    $"{operation} failed: {errors}");
            }
        }
    }
}