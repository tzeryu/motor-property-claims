using System.ComponentModel.DataAnnotations;
using Claims.Application.Claims.DTOs.Submission;
using Claims.Domain.Enums;

namespace Claims.Application.Incidents.DTOs;

public sealed class RegisterIncidentWithClaimsRequest : IValidatableObject
{
    [Required, StringLength(150)]
    public string? ClaimantName { get; init; }

    [Required, EmailAddress, StringLength(254)]
    public string? ClaimantEmail { get; init; }

    [Required, Phone, StringLength(30)]
    public string? ClaimantPhone { get; init; }

    [Required]
    public DateOnly? IncidentDate { get; init; }

    [Required, StringLength(300)]
    public string? Location { get; init; }

    [Required, StringLength(2000)]
    public string? Description { get; init; }

    [Required, MinLength(1)]
    public List<IncidentClaimRequest?>? Claims { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Claims is null || Claims.Count is < 1 or > 2)
        {
            yield return new ValidationResult(
                "Submit one or two policy-specific claims for the incident.",
                [nameof(Claims)]);
            yield break;
        }

        if (Claims.Any(claim => claim is null))
        {
            yield return new ValidationResult(
                "Claim entries cannot be null.",
                [nameof(Claims)]);
            yield break;
        }

        if (Claims.Select(claim => claim!.ClaimType).Distinct().Count() != Claims.Count)
        {
            yield return new ValidationResult(
                "The MVP accepts at most one Motor claim and one Property claim per incident.",
                [nameof(Claims)]);
        }
    }
}

public sealed class IncidentClaimRequest
{
    [EnumDataType(typeof(ClaimType))]
    public ClaimType ClaimType { get; init; }

    [Required]
    public PolicyDetailsRequest? PolicyDetails { get; init; }

    public MotorClaimDetailsRequest? MotorDetails { get; init; }

    public PropertyClaimDetailsRequest? PropertyDetails { get; init; }
}
