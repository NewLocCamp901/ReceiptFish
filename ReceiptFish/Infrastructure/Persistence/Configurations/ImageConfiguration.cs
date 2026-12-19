using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence.Configurations;

public sealed class ImageConfiguration : IEntityTypeConfiguration<Image>
{
    public void Configure(EntityTypeBuilder<Image> builder)
    {
        builder.ToTable("Images");

        builder.HasKey(x => x.ImageId);

        builder.Property(x => x.UploadedByUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(x => x.SourceType)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.FileName)
            .HasMaxLength(260)
            .IsRequired();

        builder.Property(x => x.ContentType)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.FileSizeBytes)
            .IsRequired();

        builder.Property(x => x.StorageProvider)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ObjectKey)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.BucketName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.StorageVersionId)
            .HasMaxLength(500);

        builder.Property(x => x.InputText)
            .IsRequired();

        builder.Property(x => x.MetadataJson)
            .IsRequired();

        builder.Property(x => x.UploadedUtc)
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
            .HasForeignKey(x => x.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.AccountId, x.CompanyId, x.UploadedUtc })
            .IsDescending(false, false, true);

        builder.HasIndex(x => new { x.AccountId, x.UploadedByUserId, x.UploadedUtc })
            .IsDescending(false, false, true);

        builder.HasIndex(x => new { x.AccountId, x.SourceType, x.UploadedUtc })
            .IsDescending(false, false, true);
    }
}
