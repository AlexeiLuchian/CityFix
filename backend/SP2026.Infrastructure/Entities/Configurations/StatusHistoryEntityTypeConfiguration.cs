using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SP2026.Infrastructure.Entities.Configurations;

public class StatusHistoryEntityTypeConfiguration : IEntityTypeConfiguration<StatusHistory>
{
    public void Configure(EntityTypeBuilder<StatusHistory> builder)
    {
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(r => r.Status).HasConversion<int>().IsRequired(); // stores as int 1,2,3 etc.
        builder.Property(x => x.ChangedAt).IsRequired();
        builder.Property(r => r.ChangedAt).HasColumnType("datetime2");

    }
}
