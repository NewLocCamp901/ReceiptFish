using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence.Configurations;

public sealed class ClientCompanyMembershipConfiguration : IEntityTypeConfiguration<ClientCompanyMembership>
{
    public void Configure(EntityTypeBuilder<ClientCompanyMembership> builder)
    {
        builder.ToTable("ClientCompanyMembership");

        builder.HasKey(x => x.ClientCompanyMembershipId);

        builder.Property(x => x.ClientUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(x => x.CreatedUtc)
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

        builder.HasIndex(x => new { x.AccountId, x.CompanyId, x.ClientUserId })
            .IsUnique();
    }
}
