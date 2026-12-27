namespace Claims.Domain.Entities;

/// <summary>Shared real-world event; policy-specific claims remain independent.</summary>
public sealed class Incident
{
    private readonly List<Claim> _claims = [];
    private Incident() { }

    public Incident(string incidentNumber, Guid reportedByUserId, DateOnly incidentDate, string location, string description, DateTimeOffset createdAtUtc)
    {
        if (reportedByUserId == Guid.Empty) throw new ArgumentException("A valid reporting user is required.", nameof(reportedByUserId));
        if (string.IsNullOrWhiteSpace(incidentNumber)) throw new ArgumentException("Incident number is required.", nameof(incidentNumber));
        if (string.IsNullOrWhiteSpace(location)) throw new ArgumentException("Incident location is required.", nameof(location));
        if (string.IsNullOrWhiteSpace(description)) throw new ArgumentException("Incident description is required.", nameof(description));
        Id = Guid.NewGuid(); IncidentNumber = incidentNumber.Trim(); ReportedByUserId = reportedByUserId;
        IncidentDate = incidentDate; Location = location.Trim(); Description = description.Trim(); CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public string IncidentNumber { get; private set; } = string.Empty;
    public Guid ReportedByUserId { get; private set; }
    public DateOnly IncidentDate { get; private set; }
    public string Location { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public IReadOnlyCollection<Claim> Claims => _claims.AsReadOnly();

    public void AddClaim(Claim claim)
    {
        ArgumentNullException.ThrowIfNull(claim);
        if (claim.SubmittedByUserId != ReportedByUserId) throw new InvalidOperationException("Only claims submitted by the incident reporter can be linked in this MVP.");
        if (claim.IncidentDate != IncidentDate) throw new InvalidOperationException("The claim incident date must match the shared incident.");
        if (!string.Equals(claim.IncidentLocation, Location, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("The claim incident location must match the shared incident.");
        if (_claims.Any(c => c.Id == claim.Id)) return;
        claim.LinkToIncident(this);
        _claims.Add(claim);
    }
}
