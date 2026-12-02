using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraHub.Domain.Entities;

namespace TheraHub.Infrastructure.Persistence.Configurations;

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    private readonly TheraHubDbContext _dbContext;

    public AppUserConfiguration(TheraHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("AppUser", "Sec");

        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).HasColumnName("AppUserId");

        builder.Property(u => u.PublicId)
            .ValueGeneratedOnAdd()
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(u => u.UserName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(u => u.PasswordHash)
            .IsRequired()
            .HasMaxLength(500);

        // Filter rooted at a DbContext member so EF rebinds it to the current context at query time.
        // Replaced by named filters in #34 section D.
        builder.HasQueryFilter(u => u.PracticeId == _dbContext.CurrentPracticeId && !u.IsDeleted);
    }
}
