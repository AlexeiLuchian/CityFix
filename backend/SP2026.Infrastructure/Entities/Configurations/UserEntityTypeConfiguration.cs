using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SP2026.Infrastructure.Utils;

namespace SP2026.Infrastructure.Entities.Configurations;

public class UserEntityTypeConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(u => u.Id).ValueGeneratedOnAdd();

        builder.Property(u => u.Name)
            .IsRequired()
            .HasMaxLength(Constants.User.NameMaxLength);

        builder.Property(u => u.HashPassword)
            .IsRequired()
            .HasMaxLength(Constants.User.PasswordHashMaxLength);


        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(Constants.User.EmailMaxLength);
        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.IsAdmin)
            .IsRequired();

    }
}
