using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence.Configurations;

public sealed class InboundEmailMessageConfiguration : IEntityTypeConfiguration<InboundEmailMessage>
{
    public void Configure(EntityTypeBuilder<InboundEmailMessage> builder)
    {
        builder.ToTable("InboundEmailMessages");

        builder.HasKey(x => x.InboundEmailMessageId);

        builder.Property(x => x.ResolvedClientUserId)
            .HasMaxLength(450);

        builder.Property(x => x.SenderEmail)
            .HasMaxLength(320)
            .IsRequired();

        builder.Property(x => x.Subject)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.BodyText)
            .IsRequired();

        builder.Property(x => x.ProcessingStatus)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.ReceivedUtc)
            .IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(x => x.ResolvedCompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.ResolvedClientUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.SenderEmail, x.ReceivedUtc })
            .IsDescending(false, true);
    }
}
