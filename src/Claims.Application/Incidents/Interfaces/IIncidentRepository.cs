using Claims.Domain.Entities;

namespace Claims.Application.Incidents.Interfaces;

public interface IIncidentRepository
{
    Task AddAsync(Incident incident, CancellationToken cancellationToken);
    Task AddWithClaimsAsync(Incident incident, CancellationToken cancellationToken);
    Task<Incident?> GetByIdForReporterAsync(Guid incidentId, Guid reporterUserId, CancellationToken cancellationToken);
    Task<Incident?> GetByIdAsync(Guid incidentId, CancellationToken cancellationToken);
    Task<Claim?> GetClaimForLinkingAsync(Guid claimId, Guid reporterUserId, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
