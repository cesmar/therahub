using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraHub.Domain.Entities;

namespace TheraHub.Infrastructure.Persistence.Configurations;

public class PsychologistConfiguration : IEntityTypeConfiguration<Psychologist>
{
    public void Configure(EntityTypeBuilder<Psychologist> builder)
    {
        builder.ToTable("Psychologist", "Prac");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("PsychologistId");

        builder.Property(p => p.PublicId)
            .ValueGeneratedOnAdd()
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(p => p.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.LastName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.LicenseNumber)
            .HasMaxLength(20)
            .IsUnicode(false);
    }
}
