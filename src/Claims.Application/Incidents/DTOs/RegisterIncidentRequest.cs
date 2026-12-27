using System.ComponentModel.DataAnnotations;
namespace Claims.Application.Incidents.DTOs;
public sealed class RegisterIncidentRequest
{
    [Required, StringLength(300)] public string? Location { get; init; }
    [Required, StringLength(2000)] public string? Description { get; init; }
    [Required] public DateOnly? IncidentDate { get; init; }
}
