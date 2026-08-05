using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SP2026.Infrastructure.Utils;

namespace SP2026.Infrastructure.Entities.Configurations;

public class ReportEntityTypeConfiguration : IEntityTypeConfiguration<Report>
{


    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Title).HasMaxLength(Constants.Report.TitleMaxLength).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(Constants.Report.LocationMaxLength).IsRequired();

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedAt).HasColumnType("datetime2");

        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.Description).HasMaxLength(Constants.Report.DescriptionMaxLength);
        builder.Property(x => x.Category).HasConversion<int>().IsRequired();
    }
}
