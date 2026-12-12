using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.Interfaces;
using Payment.Core.Repositories;
using Payment.Infrastructure.Data;
using Payment.Infrastructure.Repositories;
using Payment.Infrastructure.Services;

namespace Payment.Infrastructure.Extensions
{
    public static class InfraServices
    {
        public static IServiceCollection AddInfrastructureServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // Read the Payment Service database connection
            // string from the API configuration.
            var connectionString =
                configuration.GetConnectionString(
                    "PaymentConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Payment database connection string is missing.");
            }

            // Register EF Core DbContext with SQL Server.
            // AddDbContext uses a scoped lifetime by default.
            services.AddDbContext<PaymentContext>(options =>
            {
                options.UseSqlServer(connectionString);
            });

            // Register the repository implementation.
            // Each request or message scope gets its own instance.
            services.AddScoped<
                IPaymentRepository,
                PaymentRepository>();

            // Register the simulated payment provider.
            // The handler only depends on IPaymentProcessor.
            services.AddScoped<
                IPaymentProcessor,
                MockPaymentProcessor>();

            return services;
        }
    }
}