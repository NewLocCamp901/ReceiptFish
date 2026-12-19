using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence.Configurations;

public sealed class UploadPointsMonthlyConfiguration : IEntityTypeConfiguration<UploadPointsMonthly>
{
    public void Configure(EntityTypeBuilder<UploadPointsMonthly> builder)
    {
        builder.ToTable("UploadPointsMonthly");

        builder.HasKey(x => x.UploadPointsMonthlyId);

        builder.Property(x => x.YearMonth)
            .HasMaxLength(7)
            .IsFixedLength()
            .IsRequired();

        builder.Property(x => x.PointsTotal)
            .IsRequired()
            .IsConcurrencyToken();

        builder.Property(x => x.CreatedUtc)
            .IsRequired();

        builder.Property(x => x.UpdatedUtc)
            .IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.AccountId, x.YearMonth })
            .IsUnique();
    }
}
