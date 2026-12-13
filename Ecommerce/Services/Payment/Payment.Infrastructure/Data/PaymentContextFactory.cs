using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Payment.Infrastructure.Data
{
    public class PaymentContextFactory
        : IDesignTimeDbContextFactory<PaymentContext>
    {
        public PaymentContext CreateDbContext(string[] args)
        {
            var optionsBuilder =
                new DbContextOptionsBuilder<PaymentContext>();

            // Used by EF Core tools when creating or
            // applying database migrations.
            //
            // Allow an environment variable to override
            // the local development connection string.
            var connectionString =
                Environment.GetEnvironmentVariable(
                    "ConnectionStrings__PaymentConnection")
                ?? "Server=(localdb)\\MSSQLLocalDB;" +
                   "Database=PaymentDb;" +
                   "Trusted_Connection=True;" +
                   "TrustServerCertificate=True";

            optionsBuilder.UseSqlServer(connectionString);

            return new PaymentContext(optionsBuilder.Options);
        }
    }
}