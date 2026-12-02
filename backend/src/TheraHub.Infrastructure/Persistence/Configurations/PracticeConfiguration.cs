using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraHub.Domain.Entities;

namespace TheraHub.Infrastructure.Persistence.Configurations;

public class PracticeConfiguration : IEntityTypeConfiguration<Practice>
{
    public void Configure(EntityTypeBuilder<Practice> builder)
    {
        builder.ToTable("Practice", "Prac");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("PracticeId");

        builder.Property(p => p.PublicId)
            .ValueGeneratedOnAdd()
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(p => p.TaxId)
            .HasMaxLength(11)
            .IsUnicode(false);

        builder.Property(p => p.Email)
            .HasMaxLength(256);

        builder.Property(p => p.Phone)
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(p => p.RecordCodeFormat)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasQueryFilter(p => !p.IsDeleted);
    }
}
