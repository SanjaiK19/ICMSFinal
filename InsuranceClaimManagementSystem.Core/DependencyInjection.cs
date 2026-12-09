using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.Services;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InsuranceClaimManagement
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddClaimSphereServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var connectionString =
                configuration.GetConnectionString(
                    "DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Database connection string is missing.");
            }

            services.AddDbContext<ApplicationDbContext>(
                options => options.UseSqlServer(
                    connectionString,
                    sql => sql.MigrationsAssembly(
                        typeof(ApplicationDbContext)
                            .Assembly.GetName().Name)));

            // Business services

            services.AddScoped<IUserService, UserService>();

            services.AddScoped<
                IPolicyTypeService,
                PolicyTypeService>();

            services.AddScoped<
                IPolicyService,
                PolicyService>();

            services.AddScoped<
                IClaimService,
                ClaimService>();

            services.AddScoped<
                IReviewService,
                ReviewService>();

            services.AddScoped<
                IReportService,
                ReportService>();

            services.AddClaimDocumentStorage(configuration);
            var processing = configuration["Processing:Mode"] ?? "Local";
            if (!string.Equals(processing, "Local", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(processing, "Azure", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Processing:Mode must be Local or Azure.");
            if (string.Equals(processing, "Azure", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(configuration["Storage:Provider"], "AzureBlob", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Azure processing requires AzureBlob storage.");

            return services;
        }
    }
}