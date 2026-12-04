namespace TheraHub.Domain.Common;

/// <summary>An entity that belongs to one Practice (the tenant). It gets the "Tenant" query filter.</summary>
public interface ITenantEntity
{
    int PracticeId { get; }
}
