using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraHub.Domain.Entities;

namespace TheraHub.Infrastructure.Persistence.Configurations;

public class PsychologistConfiguration : IEntityTypeConfiguration<Psychologist>
{
    private readonly TheraHubDbContext _dbContext;

    public PsychologistConfiguration(TheraHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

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

        // Replaced by named filters in #34 section D.
        builder.HasQueryFilter(p => p.PracticeId == _dbContext.CurrentPracticeId && !p.IsDeleted);
    }
}
