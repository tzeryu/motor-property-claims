namespace Claims.Application.Incidents.DTOs;
public sealed record IncidentResult(Guid Id, string IncidentNumber, DateOnly IncidentDate, string Location, string Description, DateTimeOffset CreatedAtUtc, IReadOnlyList<RelatedClaimResult> Claims);
public sealed record RelatedClaimResult(Guid Id, string ClaimNumber, string ClaimType, string Status, string PolicyNumber);
