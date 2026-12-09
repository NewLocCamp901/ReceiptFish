using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence.Configurations;

public sealed class InboundEmailAttachmentConfiguration : IEntityTypeConfiguration<InboundEmailAttachment>
{
    public void Configure(EntityTypeBuilder<InboundEmailAttachment> builder)
    {
        builder.ToTable("InboundEmailAttachments");

        builder.HasKey(x => x.InboundEmailAttachmentId);

        builder.Property(x => x.FileName)
            .HasMaxLength(260)
            .IsRequired();

        builder.Property(x => x.ContentType)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.FileSizeBytes)
            .IsRequired();

        builder.Property(x => x.CreatedUtc)
            .IsRequired();

        builder.HasOne<InboundEmailMessage>()
            .WithMany()
            .HasForeignKey(x => x.InboundEmailMessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Image>()
            .WithMany()
            .HasForeignKey(x => x.ImageId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
