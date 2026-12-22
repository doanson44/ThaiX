using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ThaiX.Domain.Aggregates.QuickLinks;

namespace ThaiX.Infrastructure.Persistence.Configurations;

public sealed class QuickLinkConfiguration : IEntityTypeConfiguration<QuickLink>
{
    public void Configure(EntityTypeBuilder<QuickLink> builder)
    {
        builder.ToTable("QuickLinks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Url).IsRequired().HasMaxLength(2048);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.SortOrder).IsRequired();
        builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
        builder.HasIndex(x => x.SortOrder);
        builder.HasIndex(x => x.IsActive);
    }
}