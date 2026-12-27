using Claims.Application.Incidents.Interfaces;
using Claims.Domain.Entities;
using Claims.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Claims.Infrastructure.Repositories;

public sealed class IncidentRepository(ClaimsDbContext db) : IIncidentRepository
{
    public async Task AddAsync(Incident incident, CancellationToken cancellationToken)
    {
        await db.Incidents.AddAsync(incident, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddWithClaimsAsync(Incident incident, CancellationToken cancellationToken)
    {
        // Incident and its linked claims are added to one change tracker and
        // persisted by one SaveChanges call (one atomic database transaction).
        await db.Incidents.AddAsync(incident, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<Incident?> GetByIdForReporterAsync(Guid incidentId, Guid reporterUserId, CancellationToken cancellationToken) =>
        db.Incidents.Include(i => i.Claims)
            .SingleOrDefaultAsync(i => i.Id == incidentId && i.ReportedByUserId == reporterUserId, cancellationToken);

    public Task<Incident?> GetByIdAsync(Guid incidentId, CancellationToken cancellationToken) =>
        db.Incidents.Include(i => i.Claims)
            .SingleOrDefaultAsync(i => i.Id == incidentId, cancellationToken);

    public Task<Claim?> GetClaimForLinkingAsync(Guid claimId, Guid reporterUserId, CancellationToken cancellationToken) =>
        db.Claims.SingleOrDefaultAsync(c => c.Id == claimId && c.SubmittedByUserId == reporterUserId, cancellationToken);

    public async Task SaveChangesAsync(CancellationToken cancellationToken) =>
        await db.SaveChangesAsync(cancellationToken);
}
