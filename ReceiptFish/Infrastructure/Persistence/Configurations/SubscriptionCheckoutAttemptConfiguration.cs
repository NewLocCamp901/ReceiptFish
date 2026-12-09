using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence.Configurations;

public sealed class SubscriptionCheckoutAttemptConfiguration : IEntityTypeConfiguration<SubscriptionCheckoutAttempt>
{
    public void Configure(EntityTypeBuilder<SubscriptionCheckoutAttempt> builder)
    {
        builder.ToTable("SubscriptionCheckoutAttempts");

        builder.HasKey(x => x.SubscriptionCheckoutAttemptId);

        builder.Property(x => x.PaymentProcessor)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.ProcessorSessionId)
            .HasMaxLength(200);

        builder.Property(x => x.ProcessorPaymentIntentId)
            .HasMaxLength(200);

        builder.Property(x => x.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.Currency)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.FailureReason);

        builder.Property(x => x.CreatedUtc)
            .IsRequired();

        builder.Property(x => x.UpdatedUtc)
            .IsRequired();

        builder.HasOne(x => x.RegistrationDraft)
            .WithMany(x => x.SubscriptionCheckoutAttempts)
            .HasForeignKey(x => x.RegistrationDraftId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.RegistrationDraftId, x.Status });
    }
}
