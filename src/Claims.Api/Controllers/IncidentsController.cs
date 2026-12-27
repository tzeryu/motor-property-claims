using Claims.Application.Common.Authorization;
using Claims.Application.Incidents.Commands;
using Claims.Application.Incidents.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Claims.Api.Controllers;

[ApiController]
[Route("api/v1/incidents")]
[Authorize(Roles = RoleNames.Claimant + "," + RoleNames.ClaimsOfficer + "," + RoleNames.Manager)]
public sealed class IncidentsController(IncidentHandler handler) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = RoleNames.Claimant)]
    [ProducesResponseType(typeof(IncidentResult), StatusCodes.Status201Created)]
    public async Task<ActionResult<IncidentResult>> Register(
        [FromBody] RegisterIncidentRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId)) return Unauthorized();
        try
        {
            var result = await handler.RegisterAsync(request, userId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid incident.", Detail = ex.Message });
        }
    }

    [HttpPost("first-notice")]
    [Authorize(Roles = RoleNames.Claimant)]
    [ProducesResponseType(typeof(IncidentResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IncidentResult>> RegisterFirstNotice(
        [FromBody] RegisterIncidentWithClaimsRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId)) return Unauthorized();
        try
        {
            var result = await handler.RegisterWithClaimsAsync(request, userId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid first notice of loss.", Detail = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(IncidentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IncidentResult>> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId)) return Unauthorized();
        var result = User.IsInRole(RoleNames.Claimant)
            ? await handler.GetAsync(id, userId, cancellationToken)
            : await handler.GetForStaffAsync(id, cancellationToken);

        if (result is null) return NotFound();
        return Ok(result);
    }

    [HttpPost("{id:guid}/claims/{claimId:guid}")]
    [Authorize(Roles = RoleNames.Claimant)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LinkClaim(Guid id, Guid claimId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId)) return Unauthorized();
        try
        {
            await handler.LinkClaimAsync(id, claimId, userId, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new ProblemDetails { Title = "Claim cannot be linked.", Detail = ex.Message });
        }
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var subject = User.FindFirst("sub")?.Value;
        return Guid.TryParse(subject, out userId) && userId != Guid.Empty;
    }
}
