using Microsoft.EntityFrameworkCore;
using Payment.Core.Entities;
using PaymentEntity = Payment.Core.Entities.Payment;

namespace Payment.Infrastructure.Data
{
    public class PaymentContext : DbContext
    {
        public PaymentContext(
            DbContextOptions<PaymentContext> options)
            : base(options)
        {
        }

        public DbSet<PaymentEntity> Payments { get; set; }

        public DbSet<OutboxMessage> OutboxMessages { get; set; }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure the Payments table.
            modelBuilder.Entity<PaymentEntity>(entity =>
            {
                entity.ToTable("Payments");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.UserName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(x => x.PaymentId)
                    .IsRequired()
                    .HasMaxLength(100);

                // Explicit precision for financial values.
                entity.Property(x => x.Amount)
                    .HasPrecision(18, 2);

                // Store enum values as readable strings.
                entity.Property(x => x.Status)
                    .HasConversion<string>()
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.TransactionId)
                    .HasMaxLength(200);

                entity.Property(x => x.FailureReason)
                    .HasMaxLength(1000);

                // Prevent duplicate payment identifiers.
                entity.HasIndex(x => x.PaymentId)
                    .IsUnique();

                // Initially allow only one payment record
                // per order in our simplified payment workflow.
                entity.HasIndex(x => x.OrderId)
                    .IsUnique();

                // Prevent duplicate payment creation when
                // RabbitMQ delivers the same event again.
                entity.HasIndex(x => x.SourceEventId)
                    .IsUnique();

                // Improve queries filtered by payment status.
                entity.HasIndex(x => x.Status);
            });

            // Configure the transactional Outbox table.
            modelBuilder.Entity<OutboxMessage>(entity =>
            {
                entity.ToTable("OutboxMessages");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Type)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(x => x.Content)
                    .IsRequired();

                entity.Property(x => x.CreatedAt)
                    .IsRequired();

                entity.Property(x => x.Error)
                    .HasMaxLength(2000);

                entity.Property(x => x.RetryCount)
                    .HasDefaultValue(0);

                // Ensure every outgoing event has
                // a unique identity.
                entity.HasIndex(x => x.EventId)
                    .IsUnique();

                // Optimize the background dispatcher's
                // pending-message queries.
                entity.HasIndex(x => new
                {
                    x.ProcessedAt,
                    x.NextRetryAt,
                    x.CreatedAt
                });
            });
        }
    }
}