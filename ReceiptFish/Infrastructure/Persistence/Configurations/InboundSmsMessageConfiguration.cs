using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence.Configurations;

public sealed class InboundSmsMessageConfiguration : IEntityTypeConfiguration<InboundSmsMessage>
{
    public void Configure(EntityTypeBuilder<InboundSmsMessage> builder)
    {
        builder.ToTable("InboundSmsMessages");

        builder.HasKey(x => x.InboundSmsMessageId);

        builder.Property(x => x.ResolvedClientUserId)
            .HasMaxLength(450);

        builder.Property(x => x.SenderPhoneNumber)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.MessageBody)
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

        builder.HasIndex(x => new { x.SenderPhoneNumber, x.ReceivedUtc })
            .IsDescending(false, true);
    }
}
