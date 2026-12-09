using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence.Configurations;

public sealed class AccountantClientAccessConfiguration : IEntityTypeConfiguration<AccountantClientAccess>
{
    public void Configure(EntityTypeBuilder<AccountantClientAccess> builder)
    {
        builder.ToTable("AccountantClientAccess");

        builder.HasKey(x => x.AccountantClientAccessId);

        builder.Property(x => x.AccountantUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(x => x.ClientUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(x => x.CreatedUtc)
            .IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.AccountantUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.ClientUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.AccountId, x.AccountantUserId, x.ClientUserId })
            .IsUnique();
    }
}
