using BeadyWork.Web.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeadyWork.Web.Data.Configurations;

public class PurchaseConfiguration : IEntityTypeConfiguration<Purchase>
{
    public void Configure(EntityTypeBuilder<Purchase> builder)
    {
        builder.ToTable("purchases", t => t.HasCheckConstraint("ck_purchases_amount", "amount > 0 AND amount <= 1000000000"));
        builder.Property(p => p.ProductName).HasMaxLength(Purchase.NameMaxLength);
        builder.Property(p => p.StoreName).HasMaxLength(Purchase.NameMaxLength);
        builder.Property(p => p.Amount).HasPrecision(19, 4);
        builder.Property(p => p.Currency).HasColumnType("char(3)");
        builder.Property(p => p.Version).IsRowVersion();
        builder.HasOne<User>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Photo).WithOne().HasForeignKey<Photo>(p => p.PurchaseId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(p => new { p.UserId, p.SubmissionId }).IsUnique();
        builder.HasIndex(p => new { p.UserId, p.PurchasedDate });
    }
}
