using Claims.Application.Incidents.DTOs;
using Claims.Application.Incidents.Interfaces;
using Claims.Domain.Entities;
namespace Claims.Application.Incidents.Commands;

public sealed class IncidentHandler(IIncidentRepository repository, TimeProvider timeProvider)
{
    public async Task<IncidentResult> RegisterAsync(RegisterIncidentRequest request, Guid reporterUserId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (reporterUserId == Guid.Empty) throw new ArgumentException("A valid reporting user is required.", nameof(reporterUserId));
        if (!request.IncidentDate.HasValue || request.IncidentDate.Value > DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime))
            throw new ArgumentException("A valid incident date is required.");
        var now = timeProvider.GetUtcNow();
        var incident = new Incident($"INC-{now:yyyy}-{Guid.NewGuid().ToString("N")[..16].ToUpperInvariant()}", reporterUserId,
            request.IncidentDate.Value, request.Location ?? string.Empty, request.Description ?? string.Empty, now);
        await repository.AddAsync(incident, cancellationToken);
        return Map(incident);
    }

    public async Task<IncidentResult?> GetAsync(Guid id, Guid reporterUserId, CancellationToken cancellationToken)
    {
        var incident = await repository.GetByIdForReporterAsync(id, reporterUserId, cancellationToken);
        return incident is null ? null : Map(incident);
    }

    public async Task LinkClaimAsync(Guid incidentId, Guid claimId, Guid reporterUserId, CancellationToken cancellationToken)
    {
        var incident = await repository.GetByIdForReporterAsync(incidentId, reporterUserId, cancellationToken) ?? throw new KeyNotFoundException("Incident not found.");
        var claim = await repository.GetClaimForLinkingAsync(claimId, reporterUserId, cancellationToken) ?? throw new KeyNotFoundException("Claim not found.");
        if (claim.IncidentId.HasValue && claim.IncidentId != incidentId) throw new InvalidOperationException("Claim is already linked to another incident.");
        incident.AddClaim(claim);
        await repository.SaveChangesAsync(cancellationToken);
    }

    private static IncidentResult Map(Incident incident) => new(incident.Id, incident.IncidentNumber, incident.IncidentDate,
        incident.Location, incident.Description, incident.CreatedAtUtc,
        incident.Claims.Select(c => new RelatedClaimResult(c.Id, c.ClaimNumber, c.ClaimType.ToString(), c.Status.ToString(), c.PolicyDetails.PolicyNumber)).ToList());
}
