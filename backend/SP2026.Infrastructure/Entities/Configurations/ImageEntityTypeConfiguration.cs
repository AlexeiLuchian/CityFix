using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SP2026.Infrastructure.Utils;

namespace SP2026.Infrastructure.Entities.Configurations;

public class ImageEntityTypeConfiguration : IEntityTypeConfiguration<Image>
{
    public void Configure(EntityTypeBuilder<Image> builder)
    {
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Path).HasMaxLength(Constants.Image.PathMaxLength).IsRequired();
        builder.HasIndex(x => x.Path).IsUnique();
        builder.Property(x => x.BlobName).HasMaxLength(255).IsRequired();
    }
}
