using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence.Configurations;

public sealed class RegisteredSenderMappingConfiguration : IEntityTypeConfiguration<RegisteredSenderMapping>
{
    public void Configure(EntityTypeBuilder<RegisteredSenderMapping> builder)
    {
        builder.ToTable("RegisteredSenderMappings");

        builder.HasKey(x => x.RegisteredSenderMappingId);

        builder.Property(x => x.SenderEmail)
            .HasMaxLength(320);

        builder.Property(x => x.SenderPhoneNumber)
            .HasMaxLength(32);

        builder.Property(x => x.IsActive)
            .IsRequired();

        builder.Property(x => x.CreatedUtc)
            .IsRequired();

        builder.Property(x => x.UpdatedUtc)
            .IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.ClientUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.AccountId, x.SenderEmail })
            .IsUnique()
            .HasFilter("[IsActive] = 1 AND [SenderEmail] IS NOT NULL");

        builder.HasIndex(x => new { x.AccountId, x.SenderPhoneNumber })
            .IsUnique()
            .HasFilter("[IsActive] = 1 AND [SenderPhoneNumber] IS NOT NULL");
    }
}
