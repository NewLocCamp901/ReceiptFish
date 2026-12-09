using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence.Configurations;

public sealed class ImageRevisionConfiguration : IEntityTypeConfiguration<ImageRevision>
{
    public void Configure(EntityTypeBuilder<ImageRevision> builder)
    {
        builder.ToTable("ImageRevisions");

        builder.HasKey(x => x.ImageRevisionId);

        builder.Property(x => x.EditedByUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(x => x.PreviousObjectKey)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.NewObjectKey)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.CreatedUtc)
            .IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Image>()
            .WithMany()
            .HasForeignKey(x => x.ImageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.EditedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.ImageId, x.CreatedUtc })
            .IsDescending(false, true);
    }
}
