using BeadyWork.Web.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeadyWork.Web.Data.Configurations;

public class PendingObjectDeletionConfiguration : IEntityTypeConfiguration<PendingObjectDeletion>
{
    public void Configure(EntityTypeBuilder<PendingObjectDeletion> builder)
    {
        builder.ToTable("pending_object_deletions");
        builder.HasIndex(p => p.NextAttemptAt);
        builder.HasIndex(p => p.ObjectKey);
    }
}
