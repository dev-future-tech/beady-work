using BeadyWork.Web.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeadyWork.Web.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.Property(u => u.Currency).HasColumnType("char(3)");
        builder.HasIndex(u => new { u.Issuer, u.Subject }).IsUnique();
    }
}
