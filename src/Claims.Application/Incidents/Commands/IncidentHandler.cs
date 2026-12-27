using Claims.Application.Claims.Commands.SubmitClaim;
using Claims.Application.Claims.DTOs.Submission;
using Claims.Application.Incidents.DTOs;
using Claims.Application.Incidents.Interfaces;
using Claims.Domain.Entities;

namespace Claims.Application.Incidents.Commands;

public sealed class IncidentHandler(
    IIncidentRepository repository,
    SubmitClaimHandler claimSubmissionHandler,
    TimeProvider timeProvider)
{
    public async Task<IncidentResult> RegisterAsync(
        RegisterIncidentRequest request,
        Guid reporterUserId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var incident = CreateIncident(
            reporterUserId,
            request.IncidentDate,
            request.Location,
            request.Description);

        await repository.AddAsync(incident, cancellationToken);
        return Map(incident);
    }

    public async Task<IncidentResult> RegisterWithClaimsAsync(
        RegisterIncidentWithClaimsRequest request,
        Guid reporterUserId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (reporterUserId == Guid.Empty)
            throw new ArgumentException("A valid reporting user is required.", nameof(reporterUserId));
        if (request.Claims is null || request.Claims.Count is < 1 or > 2)
            throw new ArgumentException("Submit one or two policy-specific claims for the incident.");
        if (request.Claims.Any(item => item is null))
            throw new ArgumentException("Claim entries cannot be null.");
        if (request.Claims.Select(item => item!.ClaimType).Distinct().Count() != request.Claims.Count)
            throw new ArgumentException("Only one Motor claim and one Property claim can be submitted in this MVP.");

        var incident = CreateIncident(reporterUserId, request.IncidentDate, request.Location, request.Description);
        var claimantName = Required(request.ClaimantName, "Claimant name");
        var claimantEmail = Required(request.ClaimantEmail, "Claimant email");
        var claimantPhone = Required(request.ClaimantPhone, "Claimant phone");

        foreach (var item in request.Claims)
        {
            var claimInput = item!;
            var claimRequest = new SubmitClaimRequest
            {
                ClaimType = claimInput.ClaimType,
                ClaimantName = claimantName,
                ClaimantEmail = claimantEmail,
                ClaimantPhone = claimantPhone,
                PolicyDetails = claimInput.PolicyDetails,
                IncidentDate = incident.IncidentDate,
                IncidentLocation = incident.Location,
                IncidentDescription = incident.Description,
                MotorDetails = claimInput.MotorDetails,
                PropertyDetails = claimInput.PropertyDetails
            };

            var claim = claimSubmissionHandler.CreateDomainClaim(claimRequest, reporterUserId);
            incident.AddClaim(claim);
        }

        // The incident and all of its product-specific claims are persisted
        // together. A failed claim validation saves none of the submitted data.
        await repository.AddWithClaimsAsync(incident, cancellationToken);
        return Map(incident);
    }

    public async Task<IncidentResult?> GetAsync(Guid id, Guid reporterUserId, CancellationToken cancellationToken)
    {
        var incident = await repository.GetByIdForReporterAsync(id, reporterUserId, cancellationToken);
        return incident is null ? null : Map(incident);
    }

    public async Task<IncidentResult?> GetForStaffAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty) return null;
        var incident = await repository.GetByIdAsync(id, cancellationToken);
        return incident is null ? null : Map(incident);
    }

    public async Task LinkClaimAsync(Guid incidentId, Guid claimId, Guid reporterUserId, CancellationToken cancellationToken)
    {
        var incident = await repository.GetByIdForReporterAsync(incidentId, reporterUserId, cancellationToken)
            ?? throw new KeyNotFoundException("Incident not found.");
        var claim = await repository.GetClaimForLinkingAsync(claimId, reporterUserId, cancellationToken)
            ?? throw new KeyNotFoundException("Claim not found.");
        if (claim.IncidentId.HasValue && claim.IncidentId != incidentId)
            throw new InvalidOperationException("Claim is already linked to another incident.");

        incident.AddClaim(claim);
        await repository.SaveChangesAsync(cancellationToken);
    }

    private Incident CreateIncident(Guid reporterUserId, DateOnly? incidentDate, string? location, string? description)
    {
        if (reporterUserId == Guid.Empty)
            throw new ArgumentException("A valid reporting user is required.", nameof(reporterUserId));
        if (!incidentDate.HasValue || incidentDate.Value > DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime))
            throw new ArgumentException("A valid incident date is required.");

        var now = timeProvider.GetUtcNow();
        var suffix = Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();
        return new Incident($"INC-{now:yyyy}-{suffix}", reporterUserId, incidentDate.Value,
            location ?? string.Empty, description ?? string.Empty, now);
    }

    private static string Required(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{fieldName} is required.");
        return value.Trim();
    }

    private static IncidentResult Map(Incident incident) => new(
        incident.Id,
        incident.IncidentNumber,
        incident.IncidentDate,
        incident.Location,
        incident.Description,
        incident.CreatedAtUtc,
        incident.Claims.Select(c => new RelatedClaimResult(
            c.Id, c.ClaimNumber, c.ClaimType.ToString(), c.Status.ToString(),
            c.PolicyDetails.PolicyNumber)).ToList());
}
