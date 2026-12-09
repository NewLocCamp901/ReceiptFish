using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence.Configurations;

public sealed class UserPermissionScopeConfiguration : IEntityTypeConfiguration<UserPermissionScope>
{
    public void Configure(EntityTypeBuilder<UserPermissionScope> builder)
    {
        builder.ToTable("UserPermissionScopes", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_UserPermissionScopes_ScopeFields",
                "([ScopeType] = N'Company' AND [ScopeCompanyId] IS NOT NULL AND [ScopeClientUserId] IS NULL) OR ([ScopeType] = N'Client' AND [ScopeClientUserId] IS NOT NULL)");
        });

        builder.HasKey(x => x.UserPermissionScopeId);

        builder.Property(x => x.UserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(x => x.ScopeType)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.ScopeClientUserId)
            .HasMaxLength(450);

        builder.Property(x => x.IsAdministrator)
            .IsRequired();

        builder.Property(x => x.CanRead)
            .IsRequired();

        builder.Property(x => x.CanWrite)
            .IsRequired();

        builder.Property(x => x.CanDelete)
            .IsRequired();

        builder.Property(x => x.CreatedUtc)
            .IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(x => x.ScopeCompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.ScopeClientUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.AccountId, x.UserId, x.ScopeType, x.ScopeCompanyId, x.ScopeClientUserId });
    }
}
