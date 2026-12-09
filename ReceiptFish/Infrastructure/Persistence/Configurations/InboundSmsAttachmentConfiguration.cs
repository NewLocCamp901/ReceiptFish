using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence.Configurations;

public sealed class InboundSmsAttachmentConfiguration : IEntityTypeConfiguration<InboundSmsAttachment>
{
    public void Configure(EntityTypeBuilder<InboundSmsAttachment> builder)
    {
        builder.ToTable("InboundSmsAttachments");

        builder.HasKey(x => x.InboundSmsAttachmentId);

        builder.Property(x => x.MediaUrl)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(x => x.ContentType)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.CreatedUtc)
            .IsRequired();

        builder.HasOne<InboundSmsMessage>()
            .WithMany()
            .HasForeignKey(x => x.InboundSmsMessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Image>()
            .WithMany()
            .HasForeignKey(x => x.ImageId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
